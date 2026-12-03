using Hostpanel.Sdk.Base;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Http;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.AaPanel.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.AaPanel.Application.Operations;
using Innovayse.Hostpanel.Plugins.AaPanel.Domain;
using Innovayse.Hostpanel.Plugins.AaPanel.Infrastructure;
using Innovayse.Hostpanel.Plugins.AaPanel.Infrastructure.Configuration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Application;

/// <summary>
/// The aaPanel control panel as a Hostpanel provisioning plugin (<see cref="IProvisioningPanelPlugin"/>, with the
/// optional <see cref="IProvisioningPanelPackagesPlugin"/> and <see cref="IProvisioningPanelAccountRulesPlugin"/>). One instance serves every aaPanel server: each call carries
/// its server, and the plugin keeps no state between calls.
/// </summary>
/// <remarks>
/// <para>
/// aaPanel is a single administrator server panel: it has no hosting users, no resellers and no packages. An account
/// is therefore one website and the FTP user created with it, whose name and password are the account's login; its
/// reference is <see cref="AaPanelAccountRef"/>, <c>user@domain</c>. The package of an account is the PHP version its
/// website runs (<see cref="AaPanelPhpVersions"/>), the only website setting the API both lists and changes. Suspend
/// stops the website and unsuspend starts it.
/// </para>
/// <para>
/// Every request is signed with the server's API key, saved by the host in
/// <see cref="PanelServerConnection.AccessHash"/>, and goes through the host's transport, which validates the panel's
/// certificate unless the operator chose to trust that one server's self signed certificate. Every operation looks the
/// account up before it acts, so a repeat ends in the same state. A refusal is answered only when the panel's sentence
/// is one the plugin knows; anything else is thrown so the host retries and a service is never reported active on a
/// guess. The panel's sentences are never returned or logged. aaPanel reports no usage per website and has no single
/// sign on for a website, so those two operations are answered as not supported.
/// </para>
/// </remarks>
public sealed class AaPanelProvisioningProvider : ProvisioningProviderBase,
    IProvisioningPanelPlugin,
    IProvisioningPanelPackagesPlugin,
    IProvisioningPanelAccountRulesPlugin
{
    /// <summary>The plugin id as declared in plugin.json.</summary>
    public const string PluginId = "aapanel";

    /// <summary>The host's transport, the only way the plugin reaches a panel.</summary>
    private readonly IPanelTransport _transport;

    /// <summary>The clock the signatures and the clients' deadlines run on.</summary>
    private readonly TimeProvider _timeProvider;

    /// <summary>Creates accounts.</summary>
    private readonly AaPanelAccountCreation _creation;

    /// <summary>Removes accounts.</summary>
    private readonly AaPanelAccountTermination _termination;

    /// <summary>Moves websites to another PHP version.</summary>
    private readonly AaPanelPackageChange _packageChange;

    /// <summary>Sets the password of an account's FTP user.</summary>
    private readonly AaPanelPasswordChange _passwordChange;

    /// <summary>Stops and starts websites.</summary>
    private readonly AaPanelSiteSuspension _suspension;

    /// <summary>Tests the connection to a server.</summary>
    private readonly AaPanelConnectionTest _connectionTest;

    /// <summary>Lists the PHP versions of a server.</summary>
    private readonly AaPanelPackageListing _packageListing;

    /// <summary>Lists the accounts of a server.</summary>
    private readonly AaPanelAccountListing _accountListing;

    /// <summary>Initializes the provider; called by the plugin activator through its one public constructor.</summary>
    /// <param name="configuration">The configuration the host composed for this plugin; no server data in it.</param>
    /// <param name="logger">Structured logger.</param>
    /// <param name="transport">The host's transport, which creates the client every panel request is sent on.</param>
    public AaPanelProvisioningProvider(
        IConfiguration configuration,
        ILogger<AaPanelProvisioningProvider> logger,
        IPanelTransport transport)
        : this(configuration, logger, transport, TimeProvider.System)
    {
    }

    /// <summary>Initializes the provider with a clock the caller controls.</summary>
    /// <param name="configuration">The configuration the host composed for this plugin; no server data in it.</param>
    /// <param name="logger">Structured logger.</param>
    /// <param name="transport">The host's transport, which creates the client every panel request is sent on.</param>
    /// <param name="timeProvider">The clock the signatures and the deadlines of every panel request run on.</param>
    internal AaPanelProvisioningProvider(
        IConfiguration configuration,
        ILogger<AaPanelProvisioningProvider> logger,
        IPanelTransport transport,
        TimeProvider timeProvider)
        : base(PluginId, configuration, logger)
    {
        _transport = transport;
        _timeProvider = timeProvider;
        _creation = new AaPanelAccountCreation(logger);
        _termination = new AaPanelAccountTermination(logger);
        _packageChange = new AaPanelPackageChange();
        _passwordChange = new AaPanelPasswordChange();
        _suspension = new AaPanelSiteSuspension();
        _connectionTest = new AaPanelConnectionTest(logger);
        _packageListing = new AaPanelPackageListing();
        _accountListing = new AaPanelAccountListing();
    }

    /// <inheritdoc/>
    public async Task<PanelCreateResult> CreateAccountAsync(PanelCreateAccountContext context, CancellationToken ct)
    {
        if (AaPanelAccountCreation.InputRefusal(context) is { } invalid)
        {
            Logger.LogWarning(
                "aaPanel create for service {ServiceId} was refused before any request ({Reason}).",
                context.Service.ServiceId,
                invalid);
            return PanelCreateResult.Refused(invalid);
        }

        using var api = ApiFor(context.Server);
        return api is null
            ? PanelCreateResult.Refused(PanelRefusalReason.Other)
            : await _creation.RunAsync(api, context, ct);
    }

    /// <inheritdoc/>
    public Task<PanelActionResult> SuspendAccountAsync(PanelSuspendContext context, CancellationToken ct)
    {
        return SetSuspendedAsync(context.Server, context.Service, true, ct);
    }

    /// <inheritdoc/>
    public Task<PanelActionResult> UnsuspendAccountAsync(PanelAccountContext context, CancellationToken ct)
    {
        return SetSuspendedAsync(context.Server, context.Service, false, ct);
    }

    /// <inheritdoc/>
    public async Task<PanelActionResult> TerminateAccountAsync(PanelTerminateContext context, CancellationToken ct)
    {
        // A reference the plugin never handed out names no account, and an account that is not there is already gone.
        if (AaPanelAccountReader.ReferenceOf(context.Service) is not { } reference)
        {
            return PanelActionResult.AlreadyDone();
        }

        using var api = ApiFor(context.Server);
        return api is null
            ? PanelActionResult.Refused(PanelRefusalReason.Other)
            : await _termination.RunAsync(api, reference, context.Service, ct);
    }

    /// <inheritdoc/>
    /// <remarks>The package is a PHP version code such as <c>82</c>; see <see cref="AaPanelPhpVersions"/>.</remarks>
    public async Task<PanelActionResult> ChangePackageAsync(PanelChangePackageContext context, CancellationToken ct)
    {
        if (AaPanelAccountReader.ReferenceOf(context.Service) is not { } reference)
        {
            return PanelActionResult.NotFound();
        }

        using var api = ApiFor(context.Server);
        if (api is null)
        {
            return PanelActionResult.Refused(PanelRefusalReason.Other);
        }

        // A name that is not a version code is unknown, but an account that does not exist is answered first.
        return AaPanelPhpVersions.IsCode(context.Package.Name)
            ? await _packageChange.RunAsync(api, reference, context.Package.Name, ct)
            : await UnknownPackageAsync(api, reference, ct);
    }

    /// <inheritdoc/>
    /// <remarks>The password is the password of the account's FTP user; see <see cref="AaPanelPasswords"/>.</remarks>
    public async Task<PanelActionResult> ChangePasswordAsync(PanelChangePasswordContext context, CancellationToken ct)
    {
        if (AaPanelAccountReader.ReferenceOf(context.Service) is not { } reference)
        {
            return PanelActionResult.NotFound();
        }

        if (!AaPanelPasswords.IsAccepted(context.NewPassword))
        {
            return PanelActionResult.Refused(PanelRefusalReason.PasswordRejected);
        }

        using var api = ApiFor(context.Server);
        return api is null
            ? PanelActionResult.Refused(PanelRefusalReason.Other)
            : await _passwordChange.RunAsync(api, reference, context.NewPassword, ct);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// aaPanel's only sign in is the administrator's, to the whole server; a hosting client has no panel login, so no
    /// link can be issued.
    /// </remarks>
    public Task<PanelSsoResult> CreateSsoLinkAsync(PanelSsoContext context, CancellationToken ct)
    {
        return Task.FromResult(PanelSsoResult.NotSupported());
    }

    /// <inheritdoc/>
    /// <remarks>aaPanel's API reports no disk or traffic figures for a website.</remarks>
    public Task<PanelUsageResult> GetUsageAsync(PanelAccountContext context, CancellationToken ct)
    {
        return Task.FromResult(PanelUsageResult.NotSupported());
    }

    /// <inheritdoc/>
    public async Task<PanelConnectionTestResult> TestConnectionAsync(
        PanelTestConnectionContext context,
        CancellationToken ct)
    {
        // A server saved without a key is told apart from one whose address or key cannot be used, so the host asks the
        // operator for the right thing; nothing is sent in either case.
        if (string.IsNullOrWhiteSpace(context.Server.AccessHash))
        {
            return PanelConnectionTestResult.Failed(PanelConnectionOutcome.CredentialsMissing);
        }

        using var api = ApiFor(context.Server);
        return api is null
            ? PanelConnectionTestResult.Failed(PanelConnectionOutcome.NotConfigured)
            : await _connectionTest.RunAsync(api, context.Server.ServerId, ct);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// The same rules the create applies before any request: the user name is the FTP user's name
    /// (<see cref="AaPanelUsernames"/>) and the domain is the website's (<see cref="AaPanelDomains"/>). The panel is not
    /// contacted.
    /// </remarks>
    public Task<PanelAccountNamesCheck> CheckAccountNamesAsync(PanelAccountNamesContext context, CancellationToken ct)
    {
        return Task.FromResult(new PanelAccountNamesCheck(
            context.Username is null || AaPanelUsernames.IsValid(context.Username),
            context.DomainName is null || AaPanelDomains.IsValid(context.DomainName)));
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Every account is answered on one page; aaPanel has no resellers, so a listing of resellers is an empty page.
    /// </remarks>
    public async Task<PanelAccountListResult> ListAccountsAsync(PanelListAccountsContext context, CancellationToken ct)
    {
        if (context.Level == PanelAccountLevel.Reseller)
        {
            return PanelAccountListResult.Page([], null);
        }

        using var api = ApiFor(context.Server);
        return api is null
            ? PanelAccountListResult.Refused(PanelRefusalReason.Other)
            : await _accountListing.RunAsync(api, ct);
    }

    /// <inheritdoc/>
    /// <remarks>The packages are the PHP versions installed on the server; aaPanel sets no limits.</remarks>
    public async Task<ValueResult<IReadOnlyList<PanelPackageDetails>, PanelRefusalReason>> ListPackagesAsync(
        PanelListPackagesContext context,
        CancellationToken ct)
    {
        using var api = ApiFor(context.Server);
        return api is null
            ? ValueResult<IReadOnlyList<PanelPackageDetails>, PanelRefusalReason>.Refused(PanelRefusalReason.Other)
            : await _packageListing.RunAsync(api, ct);
    }

    /// <summary>Answers a package name that is not a PHP version code, after checking that the account exists.</summary>
    /// <param name="api">The client of the server.</param>
    /// <param name="reference">The account's reference.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>NotFound</c>, or a refusal for an unknown package.</returns>
    private static async Task<PanelActionResult> UnknownPackageAsync(
        IAaPanelApi api,
        AaPanelAccountRef reference,
        CancellationToken ct)
    {
        return await AaPanelAccountReader.FindAsync(api, reference, ct) is null
            ? PanelActionResult.NotFound()
            : PanelActionResult.Refused(PanelRefusalReason.PackageUnknown);
    }

    /// <summary>Builds the client for a server.</summary>
    /// <param name="server">The server the host saved.</param>
    /// <returns>
    /// The client, which the caller disposes, or <see langword="null"/> when the saved server cannot be called (no key,
    /// an unusable address).
    /// </returns>
    private AaPanelApiClient? ApiFor(PanelServerConnection server)
    {
        var endpoint = AaPanelEndpoint.TryCreate(server);
        if (endpoint is null)
        {
            return null;
        }

        // The server is passed so the operator's "accept a self signed certificate" setting applies to this panel only;
        // without it the certificate is validated.
        return new AaPanelApiClient(
            _transport.CreateClient(server),
            endpoint,
            new PluginHttp(_timeProvider),
            _timeProvider,
            Logger);
    }

    /// <summary>Stops or starts the website of an account.</summary>
    /// <param name="server">The server the account lives on.</param>
    /// <param name="service">The service and its account reference.</param>
    /// <param name="suspended"><see langword="true"/> to suspend, <see langword="false"/> to unsuspend.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c>, <c>AlreadyApplied</c>, <c>NotFound</c> or a refusal.</returns>
    private async Task<PanelActionResult> SetSuspendedAsync(
        PanelServerConnection server,
        PanelService service,
        bool suspended,
        CancellationToken ct)
    {
        if (AaPanelAccountReader.ReferenceOf(service) is not { } reference)
        {
            return PanelActionResult.NotFound();
        }

        using var api = ApiFor(server);
        return api is null
            ? PanelActionResult.Refused(PanelRefusalReason.Other)
            : await _suspension.RunAsync(api, reference, suspended, ct);
    }
}
