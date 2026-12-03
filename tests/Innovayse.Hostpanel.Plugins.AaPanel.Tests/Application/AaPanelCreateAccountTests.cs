using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.AaPanel.Domain.Enums;
using Innovayse.Hostpanel.Plugins.AaPanel.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.AaPanel.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Tests.Application;

/// <summary>
/// The create: success, refusals before and by the panel, duplicates, a timeout after the panel applied it, an unknown
/// PHP version, and the FTP user that fails after the website was made.
/// </summary>
public sealed class AaPanelCreateAccountTests
{
    /// <summary>Gets the harness the test runs on.</summary>
    private ProviderHarness Harness { get; } = new();

    /// <summary>
    /// A create makes the website on the PHP version of the package, with the FTP user of the host's user name and
    /// password and the client reference as the note, and answers the reference <c>user@domain</c>.
    /// </summary>
    [Fact]
    public async Task Create_NewAccount_CreatesTheWebsiteAndItsFtpUser()
    {
        var result = await Harness.Provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal(ProviderHarness.SampleReference, result.ProvisioningRef);
        var site = Assert.Single(Harness.Panel.Sites);
        Assert.Equal(ProviderHarness.SampleDomain, site.Name);
        Assert.Equal("82", site.PhpVersion);
        Assert.Equal(ProviderHarness.SampleClientReference, site.Note);
        var user = Assert.Single(Harness.Panel.FtpUsers);
        Assert.Equal(ProviderHarness.SampleUsername, user.Name);
        Assert.Equal(site.Id, user.SiteId);
        Assert.Equal(ProviderHarness.SamplePassword, user.Password);
    }

    /// <summary>The create sends the fields of aaPanel's <c>AddSite</c>, with no database and the default folder.</summary>
    [Fact]
    public async Task Create_SendsTheAddSiteFields()
    {
        await Harness.Provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None);

        var request = Assert.Single(Harness.Panel.Requests, candidate => candidate.Action == "AddSite");
        Assert.Equal("site", request.Route);
        Assert.Equal("{\"domain\":\"example.test\",\"domainlist\":[],\"count\":0}", request.Fields["webname"]);
        Assert.Equal("/www/wwwroot/example.test", request.Fields["path"]);
        Assert.Equal("0", request.Fields["type_id"]);
        Assert.Equal("PHP", request.Fields["type"]);
        Assert.Equal("82", request.Fields["version"]);
        Assert.Equal("80", request.Fields["port"]);
        Assert.Equal("true", request.Fields["ftp"]);
        Assert.Equal("false", request.Fields["sql"]);
        Assert.Equal("utf8", request.Fields["codeing"]);
    }

    /// <summary>A domain in capitals is created and referenced in lower case, as the panel stores it.</summary>
    [Fact]
    public async Task Create_DomainInCapitals_IsLowerCased()
    {
        var result = await Harness.Provider.CreateAccountAsync(
            ProviderHarness.Create(domain: "Example.TEST"),
            CancellationToken.None);

        Assert.Equal(ProviderHarness.SampleReference, result.ProvisioningRef);
        Assert.NotNull(Harness.Panel.FindSite(ProviderHarness.SampleDomain));
    }

    /// <summary>
    /// The panel applies the create and the answer never arrives: the call throws, so the service stays pending, and the
    /// repeat finds the account and answers already applied without a second website.
    /// </summary>
    [Fact]
    public async Task Create_TimeoutAfterThePanelApplied_ThrowsThenTheRepeatIsAlreadyApplied()
    {
        Harness.Panel.ApplyThenTimeOut.Add("AddSite");

        var failure = await Assert.ThrowsAsync<AaPanelApiException>(
            () => Harness.Provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None));
        var repeat = await Harness.Provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(AaPanelFailureKind.TimedOut, failure.Kind);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, repeat.Outcome);
        Assert.Equal(ProviderHarness.SampleReference, repeat.ProvisioningRef);
        Assert.Equal(ProviderHarness.SampleDomain, repeat.ExistingDomain);
        Assert.Single(Harness.Panel.Sites);
        Assert.Equal(1, Harness.Panel.CountOf("AddSite"));
    }

    /// <summary>A server that cannot be reached throws, so the host keeps the service pending and never reports it active.</summary>
    [Fact]
    public async Task Create_UnreachablePanel_ThrowsAndIsNeverActive()
    {
        var provider = Harness.ProviderOver(new UnreachablePanel());

        var failure = await Assert.ThrowsAsync<AaPanelApiException>(
            () => provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None));

        Assert.Equal(AaPanelFailureKind.TransportFailed, failure.Kind);
        Assert.DoesNotContain(UnreachablePanel.FaultText, failure.Message, StringComparison.Ordinal);
    }

    /// <summary>A website of the domain made for another client is not this account, and the create is refused.</summary>
    [Fact]
    public async Task Create_DomainTakenByAnotherWebsite_IsRefusedAsDomainInvalid()
    {
        Harness.Panel.AddSite(ProviderHarness.SampleDomain, note: "someone-else");

        var result = await Harness.Provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(PanelRefusalReason.DomainInvalid, result.Reason);
        Assert.Equal(0, Harness.Panel.CountOf("AddSite"));
    }

    /// <summary>An FTP user of the name on another website belongs to someone else, and the create is refused.</summary>
    [Fact]
    public async Task Create_UsernameTakenOnAnotherWebsite_IsRefusedAsUsernameInvalid()
    {
        Harness.Panel.AddAccount(domain: "other.example.test");

        var result = await Harness.Provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(PanelRefusalReason.UsernameInvalid, result.Reason);
        Assert.Null(Harness.Panel.FindSite(ProviderHarness.SampleDomain));
    }

    /// <summary>A package that is a version code the server does not have is refused before the website is made.</summary>
    [Fact]
    public async Task Create_PhpVersionNotInstalled_IsRefusedAsPackageUnknown()
    {
        var result = await Harness.Provider.CreateAccountAsync(ProviderHarness.Create(package: "56"), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(PanelRefusalReason.PackageUnknown, result.Reason);
        Assert.Empty(Harness.Panel.Sites);
    }

    /// <summary>The panel's own refusal of the PHP version, read from its sentence, is a package refusal too.</summary>
    [Fact]
    public async Task Create_PanelRefusesThePhpVersion_IsRefusedAsPackageUnknown()
    {
        Harness.Panel.RefuseWith["AddSite"] = "Requested PHP version does NOT exist!";

        var result = await Harness.Provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(PanelRefusalReason.PackageUnknown, result.Reason);
    }

    /// <summary>A package name that is not a PHP version code is refused before any request.</summary>
    /// <param name="package">The package name.</param>
    [Theory]
    [InlineData("starter")]
    [InlineData("8.2")]
    [InlineData("PHP-82")]
    public async Task Create_PackageIsNotAVersionCode_IsRefusedBeforeAnyRequest(string package)
    {
        var result = await Harness.Provider.CreateAccountAsync(ProviderHarness.Create(package: package), CancellationToken.None);

        Assert.Equal(PanelRefusalReason.PackageUnknown, result.Reason);
        Assert.Empty(Harness.Panel.Requests);
    }

    /// <summary>Inputs aaPanel would refuse or change are refused before any request, each with its reason.</summary>
    /// <param name="username">The user name.</param>
    /// <param name="password">The password.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="reason">The expected reason.</param>
    [Theory]
    [InlineData("ab", "Sample-pass-9154", "example.test", PanelRefusalReason.UsernameInvalid)]
    [InlineData("acme-01", "Sample-pass-9154", "example.test", PanelRefusalReason.UsernameInvalid)]
    [InlineData("acme01", "short", "example.test", PanelRefusalReason.PasswordRejected)]
    [InlineData("acme01", "pa$(reboot)ss", "example.test", PanelRefusalReason.PasswordRejected)]
    [InlineData("acme01", "pass`id`word", "example.test", PanelRefusalReason.PasswordRejected)]
    [InlineData("acme01", "Sample-pass-9154", "localhost", PanelRefusalReason.DomainInvalid)]
    [InlineData("acme01", "Sample-pass-9154", "bad_domain.test", PanelRefusalReason.DomainInvalid)]
    public async Task Create_InvalidInput_IsRefusedBeforeAnyRequest(
        string username,
        string password,
        string domain,
        PanelRefusalReason reason)
    {
        var result = await Harness.Provider.CreateAccountAsync(
            ProviderHarness.Create(username: username, password: password, domain: domain),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(reason, result.Reason);
        Assert.Empty(Harness.Panel.Requests);
    }

    /// <summary>A client reference that would not read back from the website note is refused before any request.</summary>
    [Fact]
    public async Task Create_ClientReferenceWithHtmlCharacters_IsRefusedBeforeAnyRequest()
    {
        var result = await Harness.Provider.CreateAccountAsync(
            ProviderHarness.Create(clientReference: "client<1>"),
            CancellationToken.None);

        Assert.Equal(PanelRefusalReason.Other, result.Reason);
        Assert.Empty(Harness.Panel.Requests);
    }

    /// <summary>A reseller create is refused: aaPanel has no resellers.</summary>
    [Fact]
    public async Task Create_Reseller_IsRefused()
    {
        var context = ProviderHarness.Create() with { Level = PanelAccountLevel.Reseller };

        var result = await Harness.Provider.CreateAccountAsync(context, CancellationToken.None);

        Assert.Equal(PanelRefusalReason.Other, result.Reason);
        Assert.Empty(Harness.Panel.Requests);
    }

    /// <summary>
    /// aaPanel keeps the website when its FTP user fails. The plugin then asks for the user itself, and when that is
    /// refused it deletes the website it made, so the refusal leaves nothing behind.
    /// </summary>
    [Fact]
    public async Task Create_FtpServerMissing_IsRefusedAndTheWebsiteIsRemoved()
    {
        Harness.Panel.FtpServerMissing = true;

        var result = await Harness.Provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(PanelRefusalReason.Other, result.Reason);
        Assert.Empty(Harness.Panel.Sites);
        Assert.Equal(1, Harness.Panel.CountOf("DeleteSite"));
    }

    /// <summary>
    /// A website this client's create left without its FTP user is completed by the repeat, which adds only the user.
    /// </summary>
    [Fact]
    public async Task Create_EarlierWebsiteWithoutFtpUser_AddsTheUserOnly()
    {
        var site = Harness.Panel.AddSite(ProviderHarness.SampleDomain, note: ProviderHarness.SampleClientReference);

        var result = await Harness.Provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal(0, Harness.Panel.CountOf("AddSite"));
        Assert.Equal(site.Id, Harness.Panel.FindFtpUser(ProviderHarness.SampleUsername)!.SiteId);
    }

    /// <summary>A refusal the plugin does not recognise throws, so the host retries instead of acting on a guess.</summary>
    [Fact]
    public async Task Create_UnrecognisedRefusal_Throws()
    {
        Harness.Panel.RefuseWith["AddSite"] = "Something the plugin has never seen";

        var failure = await Assert.ThrowsAsync<AaPanelApiException>(
            () => Harness.Provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None));

        Assert.Equal(AaPanelFailureKind.UnrecognisedRefusal, failure.Kind);
        Assert.DoesNotContain("never seen", failure.Message, StringComparison.Ordinal);
    }

    /// <summary>A server saved without a key is refused before any request.</summary>
    [Fact]
    public async Task Create_ServerWithoutKey_IsRefused()
    {
        var context = ProviderHarness.Create() with { Server = ProviderHarness.Server(key: null) };

        var result = await Harness.Provider.CreateAccountAsync(context, CancellationToken.None);

        Assert.Equal(PanelRefusalReason.Other, result.Reason);
        Assert.Empty(Harness.Panel.Requests);
    }
}
