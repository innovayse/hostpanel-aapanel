using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.AaPanel.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Tests.Application;

/// <summary>The account listing the host links existing accounts with, and the package listing.</summary>
public sealed class AaPanelListingTests
{
    /// <summary>Gets the harness the test runs on.</summary>
    private ProviderHarness Harness { get; } = new();

    /// <summary>
    /// Every FTP user linked to a website is an account with the reference the plugin hands out, the website's state
    /// and its PHP version; a website without an FTP user and an FTP user without a website are not accounts.
    /// </summary>
    [Fact]
    public async Task ListAccounts_ListsEveryFtpUserOfAWebsite()
    {
        Harness.Panel.AddAccount();
        Harness.Panel.AddAccount("bravo02", "bravo.example.test", running: false, phpVersion: "74");
        Harness.Panel.AddSite("noftp.example.test");
        Harness.Panel.AddFtpUser("loose03", 0, "Loose-pass-3301");

        var result = await Harness.Provider.ListAccountsAsync(
            new PanelListAccountsContext(ProviderHarness.Server(), null),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Null(result.NextCursor);
        Assert.Collection(
            result.Accounts,
            first =>
            {
                Assert.Equal(ProviderHarness.SampleReference, first.ProvisioningRef);
                Assert.Equal(ProviderHarness.SampleDomain, first.Domain);
                Assert.Equal(PanelAccountStatus.Active, first.Status);
                Assert.Equal("82", first.PackageName);
            },
            second =>
            {
                Assert.Equal("bravo02@bravo.example.test", second.ProvisioningRef);
                Assert.Equal(PanelAccountStatus.Suspended, second.Status);
                Assert.Equal("74", second.PackageName);
            });
    }

    /// <summary>A listed reference can be used for an operation: the listing links an existing account to a service.</summary>
    [Fact]
    public async Task ListAccounts_ListedReference_CanBeSuspended()
    {
        Harness.Panel.AddAccount("bravo02", "bravo.example.test");
        var listed = await Harness.Provider.ListAccountsAsync(
            new PanelListAccountsContext(ProviderHarness.Server(), null),
            CancellationToken.None);

        var result = await Harness.Provider.SuspendAccountAsync(
            new PanelSuspendContext(ProviderHarness.Server(), ProviderHarness.Service(listed.Accounts[0].ProvisioningRef), "overdue"),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
    }

    /// <summary>The listing never carries the FTP passwords the panel lists in clear text.</summary>
    [Fact]
    public async Task ListAccounts_NeverCarriesThePanelsFtpPasswords()
    {
        Harness.Panel.AddAccount();

        var result = await Harness.Provider.ListAccountsAsync(
            new PanelListAccountsContext(ProviderHarness.Server(), null),
            CancellationToken.None);

        ProvisioningContract.AssertHidesSecrets(result, "Existing-pass-1180");
        Assert.DoesNotContain(Harness.Log.Lines, line => line.Contains("Existing-pass-1180", StringComparison.Ordinal));
    }

    /// <summary>aaPanel has no resellers, so a listing of resellers is an empty page and nothing is sent.</summary>
    [Fact]
    public async Task ListAccounts_Resellers_IsAnEmptyPage()
    {
        Harness.Panel.AddAccount();

        var result = await Harness.Provider.ListAccountsAsync(
            new PanelListAccountsContext(ProviderHarness.Server(), null) { Level = PanelAccountLevel.Reseller },
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Empty(result.Accounts);
        Assert.Empty(Harness.Panel.Requests);
    }

    /// <summary>The packages are the installed PHP version codes, with no limits.</summary>
    [Fact]
    public async Task ListPackages_AreTheInstalledPhpVersions()
    {
        var result = await Harness.Provider.ListPackagesAsync(
            new PanelListPackagesContext(ProviderHarness.Server()),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal(new[] { "00", "74", "82" }, result.Value!.Select(package => package.Name).ToArray());
        Assert.All(result.Value!, package => Assert.Null(package.DiskLimitBytes));
    }
}
