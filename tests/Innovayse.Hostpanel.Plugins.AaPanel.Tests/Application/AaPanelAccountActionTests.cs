using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.AaPanel.Domain.Enums;
using Innovayse.Hostpanel.Plugins.AaPanel.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.AaPanel.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Tests.Application;

/// <summary>Suspend, unsuspend, terminate, change package and change password on an existing account.</summary>
public sealed class AaPanelAccountActionTests
{
    /// <summary>Gets the harness the test runs on.</summary>
    private ProviderHarness Harness { get; } = new();

    /// <summary>Gets the sample service.</summary>
    private static PanelService Service => ProviderHarness.Service(ProviderHarness.SampleReference);

    /// <summary>Suspend stops the website with its id and name.</summary>
    [Fact]
    public async Task Suspend_RunningWebsite_StopsIt()
    {
        var site = Harness.Panel.AddAccount();

        var result = await Harness.Provider.SuspendAccountAsync(
            new PanelSuspendContext(ProviderHarness.Server(), Service, "overdue"),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.False(site.Running);
        var request = Assert.Single(Harness.Panel.Requests, candidate => candidate.Action == "SiteStop");
        Assert.Equal(site.Id.ToString(System.Globalization.CultureInfo.InvariantCulture), request.Fields["id"]);
        Assert.Equal(site.Name, request.Fields["name"]);
    }

    /// <summary>Suspending a stopped website sends nothing and answers already applied.</summary>
    [Fact]
    public async Task Suspend_StoppedWebsite_IsAlreadyApplied()
    {
        Harness.Panel.AddAccount(running: false);

        var result = await Harness.Provider.SuspendAccountAsync(
            new PanelSuspendContext(ProviderHarness.Server(), Service, "overdue"),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, result.Outcome);
        Assert.Equal(0, Harness.Panel.CountOf("SiteStop"));
    }

    /// <summary>Unsuspending a running website sends nothing and answers already applied.</summary>
    [Fact]
    public async Task Unsuspend_RunningWebsite_IsAlreadyApplied()
    {
        Harness.Panel.AddAccount();

        var result = await Harness.Provider.UnsuspendAccountAsync(ProviderHarness.Account(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, result.Outcome);
        Assert.Equal(0, Harness.Panel.CountOf("SiteStart"));
    }

    /// <summary>
    /// A website of the domain whose FTP user is not the reference's is not this account: every action answers not
    /// found and the website is left alone; terminate answers already gone and deletes nothing.
    /// </summary>
    [Fact]
    public async Task Actions_WebsiteWithoutTheReferencesFtpUser_LeaveItAlone()
    {
        var site = Harness.Panel.AddSite(ProviderHarness.SampleDomain);
        Harness.Panel.AddFtpUser("stranger", site.Id, "Stranger-pass-1");

        var suspend = await Harness.Provider.SuspendAccountAsync(
            new PanelSuspendContext(ProviderHarness.Server(), Service, "overdue"),
            CancellationToken.None);
        var terminate = await Harness.Provider.TerminateAccountAsync(
            new PanelTerminateContext(ProviderHarness.Server(), Service, "cancelled"),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.NotFound, suspend.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, terminate.Outcome);
        Assert.True(site.Running);
        Assert.Single(Harness.Panel.Sites);
        Assert.Equal(0, Harness.Panel.CountOf("DeleteSite"));
    }

    /// <summary>Terminate asks the panel to delete the FTP users, the database and the folder with the website.</summary>
    [Fact]
    public async Task Terminate_DeletesTheWebsiteWithItsData()
    {
        var site = Harness.Panel.AddAccount();

        var result = await Harness.Provider.TerminateAccountAsync(
            new PanelTerminateContext(ProviderHarness.Server(), Service, "cancelled"),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        var request = Assert.Single(Harness.Panel.Requests, candidate => candidate.Action == "DeleteSite");
        Assert.Equal(site.Name, request.Fields["webname"]);
        Assert.Equal("1", request.Fields["ftp"]);
        Assert.Equal("1", request.Fields["database"]);
        Assert.Equal("1", request.Fields["path"]);
    }

    /// <summary>A website the panel says is gone while it is deleted is the state a termination wants.</summary>
    [Fact]
    public async Task Terminate_PanelSaysTheWebsiteIsGone_Succeeds()
    {
        Harness.Panel.AddAccount();
        Harness.Panel.RefuseWith["DeleteSite"] = "Specified site does NOT exist";

        var result = await Harness.Provider.TerminateAccountAsync(
            new PanelTerminateContext(ProviderHarness.Server(), Service, "cancelled"),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
    }

    /// <summary>A package change to the version the website already runs sends nothing.</summary>
    [Fact]
    public async Task ChangePackage_SameVersion_IsAlreadyApplied()
    {
        Harness.Panel.AddAccount(phpVersion: "82");

        var result = await Harness.Provider.ChangePackageAsync(
            new PanelChangePackageContext(ProviderHarness.Server(), Service, new PanelPackage("82")),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, result.Outcome);
        Assert.Equal(0, Harness.Panel.CountOf("SetPHPVersion"));
    }

    /// <summary>
    /// A package change to a version the server does not have is refused before it is sent, because aaPanel would write
    /// it into the web server's configuration unchecked.
    /// </summary>
    [Fact]
    public async Task ChangePackage_VersionNotInstalled_IsRefusedAsPackageUnknown()
    {
        Harness.Panel.AddAccount(phpVersion: "74");

        var result = await Harness.Provider.ChangePackageAsync(
            new PanelChangePackageContext(ProviderHarness.Server(), Service, new PanelPackage("56")),
            CancellationToken.None);

        Assert.Equal(PanelRefusalReason.PackageUnknown, result.Reason);
        Assert.Equal(0, Harness.Panel.CountOf("SetPHPVersion"));
        Assert.Equal("74", Harness.Panel.FindSite(ProviderHarness.SampleDomain)!.PhpVersion);
    }

    /// <summary>A package name that is not a version code is unknown for an account that exists.</summary>
    [Fact]
    public async Task ChangePackage_NameIsNotAVersionCode_IsRefusedAsPackageUnknown()
    {
        Harness.Panel.AddAccount();

        var result = await Harness.Provider.ChangePackageAsync(
            new PanelChangePackageContext(ProviderHarness.Server(), Service, new PanelPackage("business")),
            CancellationToken.None);

        Assert.Equal(PanelRefusalReason.PackageUnknown, result.Reason);
    }

    /// <summary>The password change sets the FTP user's password with its id and name.</summary>
    [Fact]
    public async Task ChangePassword_SetsTheFtpPassword()
    {
        Harness.Panel.AddAccount();

        var result = await Harness.Provider.ChangePasswordAsync(
            new PanelChangePasswordContext(ProviderHarness.Server(), Service, "Another-pass-2207"),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        var request = Assert.Single(Harness.Panel.Requests, candidate => candidate.Action == "SetUserPassword");
        Assert.Equal(ProviderHarness.SampleUsername, request.Fields["ftp_username"]);
        Assert.Equal("Another-pass-2207", Harness.Panel.FindFtpUser(ProviderHarness.SampleUsername)!.Password);
    }

    /// <summary>A password the shell would change is refused before any request.</summary>
    /// <param name="password">The password.</param>
    [Theory]
    [InlineData("abc")]
    [InlineData("pass$HOME")]
    [InlineData("back\\slash1")]
    [InlineData("with space1")]
    public async Task ChangePassword_UnsafePassword_IsRejectedBeforeAnyRequest(string password)
    {
        Harness.Panel.AddAccount();

        var result = await Harness.Provider.ChangePasswordAsync(
            new PanelChangePasswordContext(ProviderHarness.Server(), Service, password),
            CancellationToken.None);

        Assert.Equal(PanelRefusalReason.PasswordRejected, result.Reason);
        Assert.Empty(Harness.Panel.Requests);
    }

    /// <summary>A panel that does not accept the key fails every action with an exception, never a success.</summary>
    [Fact]
    public async Task Suspend_KeyRejected_Throws()
    {
        Harness.Panel.AddAccount();
        var server = ProviderHarness.Server(key: "a-wrong-key-0000");

        var failure = await Assert.ThrowsAsync<AaPanelApiException>(
            () => Harness.Provider.SuspendAccountAsync(new PanelSuspendContext(server, Service, "overdue"), CancellationToken.None));

        Assert.Equal(AaPanelFailureKind.CredentialsRejected, failure.Kind);
        Assert.True(Harness.Panel.FindSite(ProviderHarness.SampleDomain)!.Running);
    }

    /// <summary>Usage and single sign on are not supported by aaPanel's API.</summary>
    [Fact]
    public async Task UsageAndSso_AreNotSupported()
    {
        Harness.Panel.AddAccount();

        var usage = await Harness.Provider.GetUsageAsync(ProviderHarness.Account(), CancellationToken.None);
        var sso = await Harness.Provider.CreateSsoLinkAsync(
            new PanelSsoContext(ProviderHarness.Server(), Service, null),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.NotSupported, usage.Outcome);
        Assert.Equal(PanelOperationOutcome.NotSupported, sso.Outcome);
        Assert.Empty(Harness.Panel.Requests);
    }
}
