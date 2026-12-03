using System.Net;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.AaPanel.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Tests.Application;

/// <summary>The connection test with the saved server settings, and every way it can fail.</summary>
public sealed class AaPanelConnectionTests
{
    /// <summary>Gets the harness the test runs on.</summary>
    private ProviderHarness Harness { get; } = new();

    /// <summary>A panel that accepts the key answers connected, with its version and the number of websites.</summary>
    [Fact]
    public async Task TestConnection_AcceptedKey_ConnectsWithVersionAndCount()
    {
        Harness.Panel.AddAccount();
        Harness.Panel.AddSite("second.example.test");

        var result = await Harness.Provider.TestConnectionAsync(
            new PanelTestConnectionContext(ProviderHarness.Server()),
            CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.Connected, result.Outcome);
        Assert.Equal(FakeAaPanel.PanelVersion, result.Version);
        Assert.Equal(2, result.AccountCount);
        Assert.Equal("system", Harness.Panel.Requests[0].Route);
        Assert.Equal("GetSystemTotal", Harness.Panel.Requests[0].Action);
    }

    /// <summary>The test reads every page of a server with more websites than one page holds.</summary>
    [Fact]
    public async Task TestConnection_ManyWebsites_CountsEveryPage()
    {
        for (var index = 0; index < 250; index++)
        {
            Harness.Panel.AddSite("site" + index + ".example.test");
        }

        var result = await Harness.Provider.TestConnectionAsync(
            new PanelTestConnectionContext(ProviderHarness.Server()),
            CancellationToken.None);

        Assert.Equal(250, result.AccountCount);
        Assert.Equal(3, Harness.Panel.CountOf("getData"));
    }

    /// <summary>The panel's refusals of the key, of the caller's address and of a switched off API are authentication failures.</summary>
    /// <param name="scenario">Which refusal.</param>
    [Theory]
    [InlineData("wrong-key")]
    [InlineData("address")]
    [InlineData("api-off")]
    public async Task TestConnection_PanelRefusesTheRequest_IsAuthenticationFailed(string scenario)
    {
        var key = FakeAaPanel.ApiKey;
        switch (scenario)
        {
            case "wrong-key":
                key = "a-wrong-key-0000";
                break;
            case "address":
                Harness.Panel.AddressNotAllowed = true;
                break;
            default:
                Harness.Panel.ApiSwitchedOff = true;
                break;
        }

        var result = await Harness.Provider.TestConnectionAsync(
            new PanelTestConnectionContext(ProviderHarness.Server(key)),
            CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.AuthenticationFailed, result.Outcome);
        Assert.Null(result.Version);
    }

    /// <summary>The one hour lock after 20 failed checks is an authentication failure.</summary>
    [Fact]
    public async Task TestConnection_LockedOut_IsAuthenticationFailed()
    {
        Harness.Panel.ForcedBody = "{\"status\": false, \"msg\": \"20 consecutive verification failures, prohibited for 1 hour\"}";

        var result = await Harness.Provider.TestConnectionAsync(
            new PanelTestConnectionContext(ProviderHarness.Server()),
            CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.AuthenticationFailed, result.Outcome);
    }

    /// <summary>A panel that cannot be reached, answers a server error, not JSON, or from another host is unreachable.</summary>
    /// <param name="scenario">Which failure.</param>
    [Theory]
    [InlineData("unreachable")]
    [InlineData("server-error")]
    [InlineData("html")]
    [InlineData("other-host")]
    public async Task TestConnection_NoUsableAnswer_IsUnreachable(string scenario)
    {
        var provider = Harness.Provider;
        switch (scenario)
        {
            case "unreachable":
                provider = Harness.ProviderOver(new UnreachablePanel());
                break;
            case "server-error":
                Harness.Panel.ForcedStatus = HttpStatusCode.InternalServerError;
                break;
            case "html":
                Harness.Panel.ForcedBody = "<html><body>login</body></html>";
                break;
            default:
                Harness.Panel.AnswerFromAddress = new Uri("https://elsewhere.example.test:7800/system");
                break;
        }

        var result = await provider.TestConnectionAsync(
            new PanelTestConnectionContext(ProviderHarness.Server()),
            CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.Unreachable, result.Outcome);
    }

    /// <summary>A server saved without a key answers that the credentials are missing, and nothing is sent.</summary>
    /// <param name="key">The saved key.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task TestConnection_NoKey_IsCredentialsMissing(string? key)
    {
        var result = await Harness.Provider.TestConnectionAsync(
            new PanelTestConnectionContext(ProviderHarness.Server(key)),
            CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.CredentialsMissing, result.Outcome);
        Assert.Empty(Harness.Panel.Requests);
    }

    /// <summary>A server with an unusable host name or key is not configured, and nothing is sent.</summary>
    /// <param name="hostname">The saved host name.</param>
    /// <param name="key">The saved key.</param>
    [Theory]
    [InlineData("panel.example.test/evil", FakeAaPanel.ApiKey)]
    [InlineData("panel.example.test", "key-with-a\nnew-line")]
    public async Task TestConnection_UnusableServer_IsNotConfigured(string hostname, string? key)
    {
        var server = ProviderHarness.Server(key) with { Hostname = hostname };

        var result = await Harness.Provider.TestConnectionAsync(
            new PanelTestConnectionContext(server),
            CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.NotConfigured, result.Outcome);
        Assert.Empty(Harness.Panel.Requests);
    }

    /// <summary>
    /// The plugin asks the host's transport for the client of the saved server, so the operator's certificate setting
    /// applies to it, and never for a client without a server, whose certificate check could not be relaxed by it.
    /// </summary>
    [Fact]
    public async Task TestConnection_AsksForTheClientOfTheServer()
    {
        await Harness.Provider.TestConnectionAsync(
            new PanelTestConnectionContext(ProviderHarness.Server()),
            CancellationToken.None);

        Assert.Equal(7, Assert.Single(Harness.Transport.Servers).ServerId);
        Assert.Equal(0, Harness.Transport.ClientsWithoutServer);
    }

    /// <summary>The address is built from the saved settings: HTTPS and the default port 7800, or the saved ones.</summary>
    [Fact]
    public async Task TestConnection_UsesTheSavedSchemeAndPort()
    {
        await Harness.Provider.TestConnectionAsync(
            new PanelTestConnectionContext(ProviderHarness.Server()),
            CancellationToken.None);
        await Harness.Provider.TestConnectionAsync(
            new PanelTestConnectionContext(ProviderHarness.Server() with { Port = 8888, UseSsl = false }),
            CancellationToken.None);

        Assert.Equal("https://panel.example.test:7800/system?action=GetSystemTotal", Harness.Panel.Requests[0].Address.AbsoluteUri);
        Assert.Contains(
            Harness.Panel.Requests,
            request => request.Address.AbsoluteUri == "http://panel.example.test:8888/system?action=GetSystemTotal");
    }
}
