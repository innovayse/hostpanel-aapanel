using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.AaPanel.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Tests.Application;

/// <summary>
/// The promises of <see cref="IProvisioningPanelPlugin"/> that the compiler cannot see, checked with the SDK's own
/// <see cref="ProvisioningContract"/> against the fake panel.
/// </summary>
public sealed class AaPanelContractTests
{
    /// <summary>The password the password change sets; synthetic.</summary>
    private const string NewPassword = "Fresh-pass-6071";

    /// <summary>Gets the harness the test runs on.</summary>
    private ProviderHarness Harness { get; } = new();

    /// <summary>A repeated create makes one website and answers already applied with the same reference.</summary>
    [Fact]
    public async Task Create_Repeated_CreatesOnceThenAlreadyApplied()
    {
        var first = await ProvisioningContract.AssertCreateIsIdempotentAsync(
            Harness.Provider,
            ProviderHarness.Create(),
            3,
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(ProviderHarness.SampleReference, first.ProvisioningRef);
        Assert.Equal(1, Harness.Panel.CountOf("AddSite"));
        Assert.Single(Harness.Panel.Sites);
    }

    /// <summary>A repeated suspend stops the website once and then answers already applied.</summary>
    [Fact]
    public async Task Suspend_Repeated_StopsOnce()
    {
        Harness.Panel.AddAccount();

        var first = await ProvisioningContract.AssertSuspendIsIdempotentAsync(
            Harness.Provider,
            new PanelSuspendContext(ProviderHarness.Server(), ProviderHarness.Service(ProviderHarness.SampleReference), "overdue"),
            3,
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.False(Harness.Panel.FindSite(ProviderHarness.SampleDomain)!.Running);
        Assert.Equal(1, Harness.Panel.CountOf("SiteStop"));
    }

    /// <summary>A repeated unsuspend starts the website once and then answers already applied.</summary>
    [Fact]
    public async Task Unsuspend_Repeated_StartsOnce()
    {
        Harness.Panel.AddAccount(running: false);

        var first = await ProvisioningContract.AssertUnsuspendIsIdempotentAsync(
            Harness.Provider,
            ProviderHarness.Account(),
            3,
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.True(Harness.Panel.FindSite(ProviderHarness.SampleDomain)!.Running);
        Assert.Equal(1, Harness.Panel.CountOf("SiteStart"));
    }

    /// <summary>A repeated terminate deletes once and then answers already applied.</summary>
    [Fact]
    public async Task Terminate_Repeated_DeletesOnce()
    {
        Harness.Panel.AddAccount();

        var first = await ProvisioningContract.AssertTerminateIsIdempotentAsync(
            Harness.Provider,
            new PanelTerminateContext(ProviderHarness.Server(), ProviderHarness.Service(ProviderHarness.SampleReference), "cancelled"),
            3,
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Empty(Harness.Panel.Sites);
        Assert.Empty(Harness.Panel.FtpUsers);
        Assert.Equal(1, Harness.Panel.CountOf("DeleteSite"));
    }

    /// <summary>A repeated package change sets the PHP version once.</summary>
    [Fact]
    public async Task ChangePackage_Repeated_SetsOnce()
    {
        Harness.Panel.AddAccount(phpVersion: "74");

        var first = await ProvisioningContract.AssertChangePackageIsIdempotentAsync(
            Harness.Provider,
            new PanelChangePackageContext(ProviderHarness.Server(), ProviderHarness.Service(ProviderHarness.SampleReference), new PanelPackage("82")),
            3,
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal("82", Harness.Panel.FindSite(ProviderHarness.SampleDomain)!.PhpVersion);
        Assert.Equal(1, Harness.Panel.CountOf("SetPHPVersion"));
    }

    /// <summary>A repeated password change sets the FTP password each time and succeeds.</summary>
    [Fact]
    public async Task ChangePassword_Repeated_Succeeds()
    {
        Harness.Panel.AddAccount();

        var first = await ProvisioningContract.AssertChangePasswordIsIdempotentAsync(
            Harness.Provider,
            new PanelChangePasswordContext(ProviderHarness.Server(), ProviderHarness.Service(ProviderHarness.SampleReference), NewPassword),
            3,
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(NewPassword, Harness.Panel.FindFtpUser(ProviderHarness.SampleUsername)!.Password);
    }

    /// <summary>An account the panel does not hold is not found everywhere, and already terminated for terminate.</summary>
    /// <param name="reference">A reference of no account: well formed, or not one.</param>
    [Theory]
    [InlineData("ghost99@ghost.example.test")]
    [InlineData("ghost99")]
    public async Task UnknownAccount_IsNotFoundWithoutThrowing(string reference)
    {
        await ProvisioningContract.AssertUnknownAccountIsNotFoundAsync(
            Harness.Provider,
            ProviderHarness.Account(reference),
            new PanelPackage("82"),
            CancellationToken.None);
    }

    /// <summary>The connection test answers for a reachable panel.</summary>
    [Fact]
    public async Task TestConnection_ReachablePanel_Connects()
    {
        Harness.Panel.AddAccount();

        var result = await ProvisioningContract.AssertTestConnectionAnswersAsync(
            Harness.Provider,
            new PanelTestConnectionContext(ProviderHarness.Server()),
            CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.Connected, result.Outcome);
    }

    /// <summary>Following the account listing to its end returns every account once.</summary>
    [Fact]
    public async Task ListAccounts_IsComplete()
    {
        Harness.Panel.AddAccount();
        Harness.Panel.AddAccount("bravo02", "bravo.example.test");

        var accounts = await ProvisioningContract.AssertListAccountsIsCompleteAsync(
            Harness.Provider,
            ProviderHarness.Server(),
            10,
            CancellationToken.None);

        Assert.Equal(2, accounts.Count);
    }

    /// <summary>The package listing is well formed.</summary>
    [Fact]
    public async Task ListPackages_IsWellFormed()
    {
        var packages = await ProvisioningContract.AssertPackagesAreWellFormedAsync(
            Harness.Provider,
            ProviderHarness.Server(),
            CancellationToken.None);

        Assert.Equal(new[] { "00", "74", "82" }, packages.Select(package => package.Name).ToArray());
    }
}
