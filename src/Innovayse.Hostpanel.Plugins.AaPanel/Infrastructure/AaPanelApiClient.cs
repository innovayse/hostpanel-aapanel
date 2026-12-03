using System.Globalization;
using System.Text.Json;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Http;
using Innovayse.Hostpanel.Plugins.AaPanel.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.AaPanel.Domain;
using Innovayse.Hostpanel.Plugins.AaPanel.Domain.Enums;
using Innovayse.Hostpanel.Plugins.AaPanel.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.AaPanel.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.AaPanel.Infrastructure.Dtos;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Infrastructure;

/// <summary>
/// Calls one aaPanel server's API over the client the host's transport provides, and disposes that client with itself.
/// Every action is a signed form POST, so neither the key nor a password ever sits in an address. It logs the action,
/// the HTTP status and the reason of a refusal, and nothing the panel said. A refusal it understands is a result; every
/// answer it cannot interpret is an <see cref="AaPanelApiException"/>, so the host retries instead of acting on a guess.
/// The client never retries: a repeat is the host's decision.
/// </summary>
internal sealed class AaPanelApiClient : IAaPanelApi, IDisposable
{
    /// <summary>Signs and sends one action, owning the client the host's transport provided.</summary>
    private readonly AaPanelChannel _channel;

    /// <summary>Structured logger; it never receives a key, a name or a panel sentence.</summary>
    private readonly ILogger _logger;

    /// <summary>Initializes a new instance of the <see cref="AaPanelApiClient"/> class.</summary>
    /// <param name="http">The client the host's transport created for this operation; disposed with this one.</param>
    /// <param name="endpoint">Where the server answers and the key to sign with.</param>
    /// <param name="pluginHttp">Sends the requests and reads the answers with a deadline and a size limit.</param>
    /// <param name="timeProvider">The clock the signatures' time is read from.</param>
    /// <param name="logger">Structured logger.</param>
    public AaPanelApiClient(
        HttpClient http,
        AaPanelEndpoint endpoint,
        PluginHttp pluginHttp,
        TimeProvider timeProvider,
        ILogger logger)
    {
        _channel = new AaPanelChannel(http, endpoint, pluginHttp, timeProvider, logger);
        _logger = logger;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _channel.Dispose();
    }

    /// <inheritdoc/>
    public async Task<string?> ReadVersionAsync(CancellationToken ct)
    {
        var reply = await _channel.SendAsync(
            new AaPanelCall(AaPanelActions.SystemRoute, AaPanelActions.GetSystemTotal, []),
            ct);
        return AaPanelReplyReader.Version(reply);
    }

    /// <inheritdoc/>
    public async Task<AaPanelSite?> FindSiteAsync(string domain, CancellationToken ct)
    {
        // The panel's search matches a part of the name or the note, so only a whole name is taken.
        var sites = await ReadTableAsync(AaPanelFields.SitesTable, domain, AaPanelReplyReader.Sites, ct);
        return sites.FirstOrDefault(site => string.Equals(site.Name, domain, StringComparison.OrdinalIgnoreCase));
    }

    /// <inheritdoc/>
    public async Task<AaPanelFtpUser?> FindFtpUserAsync(string username, CancellationToken ct)
    {
        var users = await ReadTableAsync(AaPanelFields.FtpTable, username, AaPanelReplyReader.FtpUsers, ct);
        return users.FirstOrDefault(user => string.Equals(user.Name, username, StringComparison.Ordinal));
    }

    /// <inheritdoc/>
    public Task<IReadOnlyList<AaPanelSite>> ListSitesAsync(CancellationToken ct)
    {
        return ReadTableAsync(AaPanelFields.SitesTable, null, AaPanelReplyReader.Sites, ct);
    }

    /// <inheritdoc/>
    public Task<IReadOnlyList<AaPanelFtpUser>> ListFtpUsersAsync(CancellationToken ct)
    {
        return ReadTableAsync(AaPanelFields.FtpTable, null, AaPanelReplyReader.FtpUsers, ct);
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<string>> ListPhpVersionsAsync(CancellationToken ct)
    {
        var call = new AaPanelCall(AaPanelActions.SiteRoute, AaPanelActions.GetPhpVersion, []);
        var reply = await _channel.SendAsync(call, ct);
        return AaPanelReplyReader.PhpVersions(call.Name, reply);
    }

    /// <inheritdoc/>
    public async Task<AaPanelResult<AaPanelCreatedSite>> CreateSiteAsync(AaPanelNewSite site, CancellationToken ct)
    {
        // webname is JSON text: the primary domain, no further domains.
        var webName = JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["domain"] = site.Domain,
            ["domainlist"] = Array.Empty<string>(),
            ["count"] = 0,
        });
        var call = new AaPanelCall(
            AaPanelActions.SiteRoute,
            AaPanelActions.AddSite,
            [
                Pair(AaPanelFields.WebName, webName),
                Pair(AaPanelFields.Path, site.Path),
                Pair(AaPanelFields.TypeId, AaPanelFields.DefaultCategory),
                Pair(AaPanelFields.ProjectType, AaPanelFields.PhpProject),
                Pair(AaPanelFields.PhpVersion, site.PhpVersion),
                Pair(AaPanelFields.Port, AaPanelFields.HttpPort),
                Pair(AaPanelFields.NoteField, site.Note),
                Pair(AaPanelFields.Ftp, AaPanelFields.True),
                Pair(AaPanelFields.FtpUsername, site.FtpUsername),
                Pair(AaPanelFields.FtpPassword, site.FtpPassword),
                Pair(AaPanelFields.Sql, AaPanelFields.False),
                Pair(AaPanelFields.Codeing, AaPanelFields.Utf8),
            ]);
        var reply = await _channel.SendAsync(call, ct);
        if (AaPanelReplyReader.CreatedSite(call.Name, reply) is { } created)
        {
            return AaPanelResult<AaPanelCreatedSite>.Ok(created);
        }

        return AaPanelResult<AaPanelCreatedSite>.Refuse(Refusal(call, reply));
    }

    /// <inheritdoc/>
    public Task<AaPanelResult> AddFtpUserAsync(
        AaPanelSite site,
        string username,
        string password,
        CancellationToken ct)
    {
        var path = site.Path ?? AaPanelConnectionDefaults.SitesRoot + "/" + site.Name;
        return CommandAsync(
            new AaPanelCall(
                AaPanelActions.FtpRoute,
                AaPanelActions.AddFtpUser,
                [
                    Pair(AaPanelFields.FtpUsername, username),
                    Pair(AaPanelFields.FtpPassword, password),
                    Pair(AaPanelFields.Path, path),
                    Pair(AaPanelFields.NoteField, site.Name),
                    Pair(AaPanelFields.FtpSiteId, Id(site.Id)),
                ]),
            ct);
    }

    /// <inheritdoc/>
    public Task<AaPanelResult> SetSiteRunningAsync(AaPanelSite site, bool running, CancellationToken ct)
    {
        return CommandAsync(
            new AaPanelCall(
                AaPanelActions.SiteRoute,
                running ? AaPanelActions.SiteStart : AaPanelActions.SiteStop,
                [Pair(AaPanelFields.Id, Id(site.Id)), Pair(AaPanelFields.SiteName, site.Name)]),
            ct);
    }

    /// <inheritdoc/>
    public async Task<AaPanelResult> DeleteSiteAsync(AaPanelSite site, CancellationToken ct)
    {
        var call = new AaPanelCall(
            AaPanelActions.SiteRoute,
            AaPanelActions.DeleteSite,
            [
                Pair(AaPanelFields.Id, Id(site.Id)),
                Pair(AaPanelFields.DeleteName, site.Name),
                Pair(AaPanelFields.DeleteFtp, AaPanelFields.One),
                Pair(AaPanelFields.DeleteDatabase, AaPanelFields.One),
                Pair(AaPanelFields.DeletePath, AaPanelFields.One),
            ]);
        var reply = await _channel.SendAsync(call, ct);
        var plain = AaPanelReplyReader.Plain(reply)
            ?? throw AaPanelReplyReader.Malformed(call.Name, reply.HttpStatus, "the answer has no status");

        // A website that is already gone is the state a deletion wants.
        return plain.Done || AaPanelRefusals.IsSiteMissing(plain.Message)
            ? AaPanelResult.Accept()
            : AaPanelResult.Refuse(Classify(call, reply, plain.Message));
    }

    /// <inheritdoc/>
    public Task<AaPanelResult> SetPhpVersionAsync(AaPanelSite site, string phpVersion, CancellationToken ct)
    {
        return CommandAsync(
            new AaPanelCall(
                AaPanelActions.SiteRoute,
                AaPanelActions.SetPhpVersion,
                [Pair(AaPanelFields.PhpSiteName, site.Name), Pair(AaPanelFields.PhpVersion, phpVersion)]),
            ct);
    }

    /// <inheritdoc/>
    public Task<AaPanelResult> SetFtpPasswordAsync(AaPanelFtpUser user, string password, CancellationToken ct)
    {
        return CommandAsync(
            new AaPanelCall(
                AaPanelActions.FtpRoute,
                AaPanelActions.SetFtpPassword,
                [
                    Pair(AaPanelFields.Id, Id(user.Id)),
                    Pair(AaPanelFields.FtpUsername, user.Name),
                    Pair(AaPanelFields.NewPassword, password),
                ]),
            ct);
    }

    /// <summary>Builds one form field.</summary>
    /// <param name="name">The field name.</param>
    /// <param name="value">The field value in clear text.</param>
    /// <returns>The pair.</returns>
    private static KeyValuePair<string, string> Pair(string name, string value)
    {
        return new KeyValuePair<string, string>(name, value);
    }

    /// <summary>Writes an id the way the panel reads it.</summary>
    /// <param name="id">The id.</param>
    /// <returns>The id as invariant digits.</returns>
    private static string Id(long id)
    {
        return id.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Reads every page of a table, oldest row first, until a page holds fewer rows than were asked for.
    /// </summary>
    /// <typeparam name="T">The kind of row.</typeparam>
    /// <param name="table">The table.</param>
    /// <param name="search">The search text, or <see langword="null"/> for every row.</param>
    /// <param name="read">Reads the rows of one page.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The rows.</returns>
    /// <exception cref="AaPanelApiException">The panel answered more pages than the plugin reads.</exception>
    private async Task<IReadOnlyList<T>> ReadTableAsync<T>(
        string table,
        string? search,
        Func<string, AaPanelReply, IReadOnlyList<T>> read,
        CancellationToken ct)
    {
        var rows = new List<T>();
        for (var page = 1; page <= AaPanelConnectionDefaults.MaxPages; page++)
        {
            var arguments = new List<KeyValuePair<string, string>>
            {
                Pair(AaPanelFields.Table, table),
                Pair(AaPanelFields.Page, page.ToString(CultureInfo.InvariantCulture)),
                Pair(AaPanelFields.Limit, AaPanelConnectionDefaults.PageSize.ToString(CultureInfo.InvariantCulture)),
                Pair(AaPanelFields.Order, AaPanelFields.ById),
                Pair(AaPanelFields.Type, AaPanelFields.AllTypes),
            };
            if (search is not null)
            {
                arguments.Add(Pair(AaPanelFields.Search, search));
            }

            var call = new AaPanelCall(AaPanelActions.DataRoute, AaPanelActions.GetData, arguments);
            var reply = await _channel.SendAsync(call, ct);
            var pageRows = read(call.Name, reply);
            rows.AddRange(pageRows);
            if (pageRows.Count < AaPanelConnectionDefaults.PageSize)
            {
                return rows;
            }
        }

        throw new AaPanelApiException(
            AaPanelActions.DataRoute + "/" + AaPanelActions.GetData,
            AaPanelFailureKind.MalformedAnswer,
            null,
            "the listing did not end within the pages the plugin reads");
    }

    /// <summary>Sends an action that returns a plain answer; the answer becomes accepted or a classified refusal.</summary>
    /// <param name="call">The action.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted, or the reason the panel refused.</returns>
    /// <exception cref="AaPanelApiException">The answer is not a plain answer, or a refusal the plugin does not know.</exception>
    private async Task<AaPanelResult> CommandAsync(AaPanelCall call, CancellationToken ct)
    {
        var reply = await _channel.SendAsync(call, ct);
        var plain = AaPanelReplyReader.Plain(reply)
            ?? throw AaPanelReplyReader.Malformed(call.Name, reply.HttpStatus, "the answer has no status");
        return plain.Done ? AaPanelResult.Accept() : AaPanelResult.Refuse(Classify(call, reply, plain.Message));
    }

    /// <summary>Reads the refusal of an answer that is not the success of its action.</summary>
    /// <param name="call">The action.</param>
    /// <param name="reply">The answer.</param>
    /// <returns>The reason.</returns>
    /// <exception cref="AaPanelApiException">
    /// The answer is not a plain answer, or a plain answer of success where a value was expected, or a refusal the
    /// plugin does not know.
    /// </exception>
    private PanelRefusalReason Refusal(AaPanelCall call, AaPanelReply reply)
    {
        // A success that is not the value the action answers leaves the outcome unknown.
        if (AaPanelReplyReader.Plain(reply) is not { Done: false } plain)
        {
            throw AaPanelReplyReader.Malformed(call.Name, reply.HttpStatus, "the answer is neither the value nor a refusal");
        }

        return Classify(call, reply, plain.Message);
    }

    /// <summary>Picks the refusal reason for a sentence.</summary>
    /// <param name="call">The action.</param>
    /// <param name="reply">The answer.</param>
    /// <param name="sentence">The panel's sentence.</param>
    /// <returns>The reason.</returns>
    /// <exception cref="AaPanelApiException">The sentence is not one the plugin knows.</exception>
    private PanelRefusalReason Classify(AaPanelCall call, AaPanelReply reply, string? sentence)
    {
        if (AaPanelRefusals.Classify(sentence) is not { } known)
        {
            throw new AaPanelApiException(
                call.Name,
                AaPanelFailureKind.UnrecognisedRefusal,
                reply.HttpStatus,
                "the panel refused for a reason the plugin does not recognise");
        }

        _logger.LogWarning("aaPanel {Action} was refused ({Reason}).", call.Name, known);
        return known;
    }
}
