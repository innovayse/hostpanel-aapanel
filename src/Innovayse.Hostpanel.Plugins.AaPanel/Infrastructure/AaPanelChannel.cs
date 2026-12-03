using System.Net;
using System.Net.Http.Headers;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Http;
using Innovayse.Hostpanel.Plugins.AaPanel.Domain.Enums;
using Innovayse.Hostpanel.Plugins.AaPanel.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.AaPanel.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.AaPanel.Infrastructure.Dtos;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Infrastructure;

/// <summary>
/// The HTTP exchange with one aaPanel server: signs one action, sends it as a form POST on the client the host's
/// transport provided, reads the answer with a deadline and a size limit, stops on the panel's answers about the
/// signature and the caller's address, and turns every fault into an <see cref="AaPanelApiException"/>. It disposes that
/// client with itself. It decides nothing about what an answer means for an account: that is the job of
/// <see cref="AaPanelApiClient"/>. It logs the action, the HTTP status and the kind of a fault, and nothing the panel
/// said.
/// </summary>
internal sealed class AaPanelChannel : IDisposable
{
    /// <summary>The most bytes of an answer the client reads; a longer answer is not the panel's API.</summary>
    public const int MaxResponseBytes = 16 * 1024 * 1024;

    /// <summary>How long the answer's headers may take to arrive after the request is sent.</summary>
    public static readonly TimeSpan HeadersTimeout = TimeSpan.FromSeconds(60);

    /// <summary>How long reading an answer's body may take, counted from the moment the headers arrived.</summary>
    public static readonly TimeSpan BodyTimeout = TimeSpan.FromSeconds(60);

    /// <summary>The media type the plugin asks the panel to answer in.</summary>
    private const string JsonMediaType = "application/json";

    /// <summary>The client from the host's transport; the host owns its connection pool.</summary>
    private readonly HttpClient _http;

    /// <summary>Where the server answers and the key the requests are signed with.</summary>
    private readonly AaPanelEndpoint _endpoint;

    /// <summary>Sends the requests and reads the answers with a deadline, a size limit and one kind of fault.</summary>
    private readonly PluginHttp _pluginHttp;

    /// <summary>The clock the signature's time is read from.</summary>
    private readonly TimeProvider _timeProvider;

    /// <summary>Structured logger; it never receives a key, a name or a panel sentence.</summary>
    private readonly ILogger _logger;

    /// <summary>Initializes a new instance of the <see cref="AaPanelChannel"/> class.</summary>
    /// <param name="http">The client the host's transport created for this operation; disposed with this one.</param>
    /// <param name="endpoint">Where the server answers and the key to sign with.</param>
    /// <param name="pluginHttp">Sends the requests and reads the answers with a deadline and a size limit.</param>
    /// <param name="timeProvider">The clock the signature's time is read from.</param>
    /// <param name="logger">Structured logger.</param>
    public AaPanelChannel(
        HttpClient http,
        AaPanelEndpoint endpoint,
        PluginHttp pluginHttp,
        TimeProvider timeProvider,
        ILogger logger)
    {
        _http = http;
        _endpoint = endpoint;
        _pluginHttp = pluginHttp;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _http.Dispose();
    }

    /// <summary>Sends one action and reads its answer.</summary>
    /// <param name="call">The action.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The answer, whatever it says about the action.</returns>
    /// <exception cref="AaPanelApiException">
    /// The panel could not be reached or answered too slowly, the answer came from another host, is a redirect, is too
    /// large, is not a success status, is not JSON, or says that the signature or the caller's address is not accepted.
    /// </exception>
    public async Task<AaPanelReply> SendAsync(AaPanelCall call, CancellationToken ct)
    {
        using var message = BuildRequest(call);
        int? status = null;
        try
        {
            using var response = await _pluginHttp.SendAsync(_http, message, HeadersTimeout, ct);
            status = (int)response.StatusCode;

            // An answer from another host is not the panel's, whatever status it carries, and its body is not read.
            PluginHttp.EnsureFinalHost(response, _endpoint.BaseAddress);
            ThrowForStatus(call, response.StatusCode);

            var bytes = await _pluginHttp.ReadBoundedAsync(response, MaxResponseBytes, BodyTimeout, ct);
            var reply = AaPanelReplyReader.Parse(call.Name, status.Value, bytes);
            ThrowIfRequestRejected(call, reply);
            return reply;
        }
        catch (PluginHttpException ex)
        {
            throw Failure(call.Name, status, ex.Fault);
        }
    }

    /// <summary>
    /// Decides the statuses that need no body. aaPanel answers its API with HTTP 200, a refusal included. It answers a
    /// request it does not treat as an API call (its API is switched off, or the signature fields are missing) with a
    /// redirect to its login page, which is not followed: the request carried the signature, and the address it names is
    /// not the API. Any other status is not an answer of the API, and the outcome is unknown.
    /// </summary>
    /// <param name="call">The action.</param>
    /// <param name="statusCode">The status of the answer.</param>
    /// <exception cref="AaPanelApiException">The status is a redirect or not a success.</exception>
    private void ThrowForStatus(AaPanelCall call, HttpStatusCode statusCode)
    {
        var status = (int)statusCode;
        if (status is >= 300 and < 400)
        {
            _logger.LogWarning("aaPanel {Action} was redirected (HTTP {Status}); the API is off.", call.Name, status);
            throw new AaPanelApiException(
                call.Name,
                AaPanelFailureKind.ApiDisabled,
                status,
                "the panel redirected the request: its API is switched off or did not see a signature");
        }

        if (status is < 200 or >= 300)
        {
            _logger.LogWarning("aaPanel {Action} answered HTTP {Status}.", call.Name, status);
            throw new AaPanelApiException(call.Name, AaPanelFailureKind.UnexpectedStatus, status, "unexpected status");
        }
    }

    /// <summary>
    /// Stops on the answers of the panel's request check, which come before any action runs: a signature that does not
    /// match the key, an address that is not on the allow list, and the one hour lock after 20 failed checks.
    /// </summary>
    /// <param name="call">The action.</param>
    /// <param name="reply">The answer.</param>
    /// <exception cref="AaPanelApiException">The answer is one of the request check's refusals.</exception>
    private void ThrowIfRequestRejected(AaPanelCall call, AaPanelReply reply)
    {
        if (AaPanelReplyReader.Plain(reply) is not { Done: false, Message: { } sentence })
        {
            return;
        }

        var text = sentence.Trim();
        AaPanelFailureKind? kind = null;
        if (string.Equals(text, AaPanelFields.SignatureRejected, StringComparison.OrdinalIgnoreCase))
        {
            kind = AaPanelFailureKind.CredentialsRejected;
        }
        else if (text.StartsWith(AaPanelFields.AddressRejectedStart, StringComparison.OrdinalIgnoreCase))
        {
            kind = AaPanelFailureKind.AddressNotAllowed;
        }
        else if (string.Equals(text, AaPanelFields.LockedOut, StringComparison.OrdinalIgnoreCase))
        {
            kind = AaPanelFailureKind.LockedOut;
        }

        if (kind is { } rejected)
        {
            // The sentence of a refused address names the address; only the kind is logged.
            _logger.LogWarning("aaPanel {Action} was not allowed ({Kind}).", call.Name, rejected);
            throw new AaPanelApiException(
                call.Name,
                rejected,
                reply.HttpStatus,
                "the panel did not accept the signature or the caller's address");
        }
    }

    /// <summary>Builds the signed form POST of an action.</summary>
    /// <param name="call">The action.</param>
    /// <returns>The request; the caller disposes it.</returns>
    private HttpRequestMessage BuildRequest(AaPanelCall call)
    {
        var fields = _endpoint.Sign(_timeProvider.GetUtcNow()).Concat(call.Arguments).ToList();
        var message = new HttpRequestMessage(HttpMethod.Post, _endpoint.ActionUri(call.Route, call.Action))
        {
            Content = new FormUrlEncodedContent(fields),
        };
        message.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(JsonMediaType));
        return message;
    }

    /// <summary>
    /// Turns a fault <see cref="PluginHttp"/> reported into the failure the host retries on. The fault itself is
    /// dropped: only the action and the kind of fault are logged, because the text of a transport fault can name the
    /// address.
    /// </summary>
    /// <param name="action">The action that was called.</param>
    /// <param name="status">The HTTP status of the answer, or <see langword="null"/> when none had arrived.</param>
    /// <param name="fault">The kind of fault.</param>
    /// <returns>The exception to throw, with no inner exception.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="fault"/> is not a known fault.</exception>
    private AaPanelApiException Failure(string action, int? status, PluginHttpFault fault)
    {
        _logger.LogWarning("aaPanel {Action} could not get a usable answer ({Fault}).", action, fault);
        return fault switch
        {
            PluginHttpFault.TooLarge => new AaPanelApiException(
                action,
                AaPanelFailureKind.ResponseTooLarge,
                status,
                "the answer is too large"),
            PluginHttpFault.UnexpectedHost => new AaPanelApiException(
                action,
                AaPanelFailureKind.UnexpectedHost,
                status,
                "the answer did not come from the panel's address"),
            PluginHttpFault.Transport => new AaPanelApiException(
                action,
                AaPanelFailureKind.TransportFailed,
                status,
                "the connection to the panel failed"),
            PluginHttpFault.TimedOut => new AaPanelApiException(
                action,
                AaPanelFailureKind.TimedOut,
                status,
                "the panel did not answer in time"),
            _ => throw new ArgumentOutOfRangeException(nameof(fault), fault, "Unknown plugin HTTP fault."),
        };
    }
}
