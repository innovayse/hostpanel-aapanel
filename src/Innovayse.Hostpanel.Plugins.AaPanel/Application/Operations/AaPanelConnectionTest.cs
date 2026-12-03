using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.AaPanel.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.AaPanel.Domain.Enums;
using Innovayse.Hostpanel.Plugins.AaPanel.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Application.Operations;

/// <summary>
/// The connection test: it answers for every kind of failure instead of throwing, and says why in the host's terms. The
/// outcome of a failed test is decided by the kind of the failure only: a cancellation the host asked for, and a fault
/// of the plugin itself, are not an answer about the panel and propagate.
/// </summary>
internal sealed class AaPanelConnectionTest
{
    /// <summary>Structured logger; it never receives a key, a name or a panel sentence.</summary>
    private readonly ILogger _logger;

    /// <summary>Initializes a new instance of the <see cref="AaPanelConnectionTest"/> class.</summary>
    /// <param name="logger">Structured logger.</param>
    public AaPanelConnectionTest(ILogger logger)
    {
        _logger = logger;
    }

    /// <summary>Reads the version with a signed request, then counts the websites.</summary>
    /// <param name="api">The client of the server.</param>
    /// <param name="serverId">The server, for the log line.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Connected with the version and the website count, or why not.</returns>
    public async Task<PanelConnectionTestResult> RunAsync(IAaPanelApi api, int serverId, CancellationToken ct)
    {
        try
        {
            var version = await api.ReadVersionAsync(ct);
            var sites = await api.ListSitesAsync(ct);
            return PanelConnectionTestResult.Connected(version, sites.Count);
        }
        catch (AaPanelApiException ex)
        {
            // Finding out that the panel cannot be used is this operation's purpose, so it answers instead of throwing.
            // Only the kind is logged: the message and the fault behind it are never kept.
            _logger.LogWarning("aaPanel connection test failed for server {ServerId} ({Kind}).", serverId, ex.Kind);
            return PanelConnectionTestResult.Failed(OutcomeOf(ex.Kind));
        }
    }

    /// <summary>Maps the kind of a failed call to the outcome the connection test reports.</summary>
    /// <param name="kind">Why the call failed.</param>
    /// <returns>
    /// <see cref="PanelConnectionOutcome.AuthenticationFailed"/> when the panel refused the key, the caller's address or
    /// the API itself, otherwise <see cref="PanelConnectionOutcome.Unreachable"/>: the panel gave no usable answer.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">The kind is not one the plugin defines.</exception>
    private static PanelConnectionOutcome OutcomeOf(AaPanelFailureKind kind)
    {
        return kind switch
        {
            AaPanelFailureKind.CredentialsRejected
                or AaPanelFailureKind.AddressNotAllowed
                or AaPanelFailureKind.LockedOut
                or AaPanelFailureKind.ApiDisabled => PanelConnectionOutcome.AuthenticationFailed,
            AaPanelFailureKind.UnexpectedStatus
                or AaPanelFailureKind.ResponseTooLarge
                or AaPanelFailureKind.TimedOut
                or AaPanelFailureKind.MalformedAnswer
                or AaPanelFailureKind.UnrecognisedRefusal
                or AaPanelFailureKind.TransportFailed
                or AaPanelFailureKind.UnexpectedHost => PanelConnectionOutcome.Unreachable,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "The failure kind is not defined."),
        };
    }
}
