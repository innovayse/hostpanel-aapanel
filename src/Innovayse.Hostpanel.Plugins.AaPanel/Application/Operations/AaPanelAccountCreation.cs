using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.AaPanel.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.AaPanel.Domain;
using Innovayse.Hostpanel.Plugins.AaPanel.Domain.Enums;
using Innovayse.Hostpanel.Plugins.AaPanel.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Application.Operations;

/// <summary>
/// Creates the account of a service: an aaPanel website on the domain, running the PHP version the package names, with
/// an FTP user of the host's user name and password, and the client reference as the website's note. It looks the
/// account up before it acts, so a repeat after a lost answer finds the account and answers that it already exists
/// instead of creating a second one or failing on a duplicate. aaPanel creates a website synchronously, so there is no
/// pending state.
/// </summary>
internal sealed class AaPanelAccountCreation
{
    /// <summary>The name of the panel action a failure of the create is reported under.</summary>
    private const string CreateAction = "AddSite";

    /// <summary>Structured logger; it never receives a password, a name or a panel sentence.</summary>
    private readonly ILogger _logger;

    /// <summary>Initializes a new instance of the <see cref="AaPanelAccountCreation"/> class.</summary>
    /// <param name="logger">Structured logger.</param>
    public AaPanelAccountCreation(ILogger logger)
    {
        _logger = logger;
    }

    /// <summary>Checks the level, user name, password, domain, package and client reference before any request.</summary>
    /// <param name="context">The create.</param>
    /// <returns>The reason to refuse with, or <see langword="null"/> when every input can be sent.</returns>
    public static PanelRefusalReason? InputRefusal(PanelCreateAccountContext context)
    {
        // aaPanel has a single administrator and no resellers; a website in place of a reseller would sell less.
        if (context.Level == PanelAccountLevel.Reseller)
        {
            return PanelRefusalReason.Other;
        }

        if (!AaPanelUsernames.IsValid(context.Username))
        {
            return PanelRefusalReason.UsernameInvalid;
        }

        if (!AaPanelPasswords.IsAccepted(context.Password))
        {
            return PanelRefusalReason.PasswordRejected;
        }

        if (!AaPanelDomains.IsValid(context.DomainName))
        {
            return PanelRefusalReason.DomainInvalid;
        }

        if (!AaPanelPhpVersions.IsCode(context.Package.Name))
        {
            return PanelRefusalReason.PackageUnknown;
        }

        return AaPanelClientReferences.IsValid(context.Client.ClientReference) ? null : PanelRefusalReason.Other;
    }

    /// <summary>Creates the account on a server whose inputs were checked.</summary>
    /// <param name="api">The client of the server.</param>
    /// <param name="context">The create.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Created, already existing, or a refusal.</returns>
    /// <remarks>
    /// <para>
    /// The website and its FTP user are the account. When both exist and belong together the create is a repeat and
    /// answers already exists, before the package is looked at, so a repeat stays a success when the PHP version has
    /// been removed since. A website of the domain whose note is this client's reference and that has no FTP user is
    /// what is left of an earlier attempt whose FTP user failed, and only the FTP user is added. Any other website of the
    /// domain, or an FTP user of the name on another website, belongs to someone else and the create is refused.
    /// </para>
    /// <para>
    /// aaPanel keeps a website whose FTP user it could not create. The plugin then adds the user itself, and when that is
    /// refused too it deletes the website it just made, so a refused create leaves nothing behind.
    /// </para>
    /// </remarks>
    public async Task<PanelCreateResult> RunAsync(
        IAaPanelApi api,
        PanelCreateAccountContext context,
        CancellationToken ct)
    {
        var reference = AaPanelAccountRef.Create(context.Username, context.DomainName);
        var note = context.Client.ClientReference;
        var found = await AaPanelAccountReader.ReadAsync(api, reference, ct);
        if (found.IsComplete)
        {
            return PanelCreateResult.AlreadyExists(reference.Text, reference.Domain);
        }

        if (found.FtpUser is not null)
        {
            return PanelCreateResult.Refused(PanelRefusalReason.UsernameInvalid);
        }

        if (found.Site is { } existing)
        {
            return string.Equals(existing.Note, note, StringComparison.Ordinal)
                ? await CompleteAsync(api, context, reference, existing, false, ct)
                : PanelCreateResult.Refused(PanelRefusalReason.DomainInvalid);
        }

        // The panel writes whatever version it is given into the web server's configuration, so the package is checked
        // against the installed versions first.
        var versions = await api.ListPhpVersionsAsync(ct);
        if (!versions.Contains(context.Package.Name, StringComparer.Ordinal))
        {
            return PanelCreateResult.Refused(PanelRefusalReason.PackageUnknown);
        }

        var created = await api.CreateSiteAsync(
            AaPanelNewSite.For(reference, context.Package.Name, note, context.Password),
            ct);
        if (created.Outcome == AaPanelOutcome.Refused)
        {
            return await AfterRefusalAsync(api, reference, created.Refusal, context.Service.ServiceId, ct);
        }

        if (created.Value.FtpCreated)
        {
            LogCreated(context);
            return PanelCreateResult.Created(reference.Text);
        }

        // The website is listed by its id; one that is not is an answer the plugin cannot act on.
        var site = await api.FindSiteAsync(reference.Domain, ct);
        return site is not null && site.Id == created.Value.SiteId
            ? await CompleteAsync(api, context, reference, site, true, ct)
            : throw new AaPanelApiException(
                CreateAction,
                AaPanelFailureKind.MalformedAnswer,
                null,
                "the panel does not list the website it reported as created");
    }

    /// <summary>
    /// Adds the FTP user to a website of this create that has none. When the panel refuses and the website was made by
    /// this call, the website is deleted, so the refusal leaves nothing behind.
    /// </summary>
    /// <param name="api">The client of the server.</param>
    /// <param name="context">The create.</param>
    /// <param name="reference">The account's reference.</param>
    /// <param name="site">The website.</param>
    /// <param name="madeNow"><see langword="true"/> when this call created the website.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Created, or the refusal.</returns>
    private async Task<PanelCreateResult> CompleteAsync(
        IAaPanelApi api,
        PanelCreateAccountContext context,
        AaPanelAccountRef reference,
        AaPanelSite site,
        bool madeNow,
        CancellationToken ct)
    {
        var added = await api.AddFtpUserAsync(site, reference.Username, context.Password, ct);
        if (added.Outcome == AaPanelOutcome.Accepted)
        {
            LogCreated(context);
            return PanelCreateResult.Created(reference.Text);
        }

        if (madeNow)
        {
            await api.DeleteSiteAsync(site, ct);
        }

        _logger.LogWarning(
            "aaPanel refused the FTP user of service {ServiceId} ({Reason}).",
            context.Service.ServiceId,
            added.Refusal);
        return PanelCreateResult.Refused(added.Refusal);
    }

    /// <summary>
    /// Answers a refused create. The answer of an earlier attempt may have been lost, or a concurrent attempt may have
    /// won: a refusal is final only when the account is still not there.
    /// </summary>
    /// <param name="api">The client of the server.</param>
    /// <param name="reference">The account's reference.</param>
    /// <param name="refusal">Why the panel refused.</param>
    /// <param name="serviceId">The service, for the log line.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Already exists, or the refusal.</returns>
    private async Task<PanelCreateResult> AfterRefusalAsync(
        IAaPanelApi api,
        AaPanelAccountRef reference,
        PanelRefusalReason refusal,
        int serviceId,
        CancellationToken ct)
    {
        var after = await AaPanelAccountReader.ReadAsync(api, reference, ct);
        if (after.IsComplete)
        {
            return PanelCreateResult.AlreadyExists(reference.Text, reference.Domain);
        }

        _logger.LogWarning("aaPanel refused to create the account of service {ServiceId} ({Reason}).", serviceId, refusal);
        return PanelCreateResult.Refused(refusal);
    }

    /// <summary>Logs a created account by its service and server only.</summary>
    /// <param name="context">The create.</param>
    private void LogCreated(PanelCreateAccountContext context)
    {
        _logger.LogInformation(
            "aaPanel account created for service {ServiceId} on server {ServerId}.",
            context.Service.ServiceId,
            context.Server.ServerId);
    }
}
