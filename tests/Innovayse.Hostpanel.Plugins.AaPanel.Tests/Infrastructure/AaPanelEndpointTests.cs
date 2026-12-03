using Innovayse.Hostpanel.Plugins.AaPanel.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.AaPanel.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Tests.Infrastructure;

/// <summary>The address of an action and the request signature of aaPanel's API.</summary>
public sealed class AaPanelEndpointTests
{
    /// <summary>
    /// The signature is <c>request_time</c> in Unix seconds and <c>request_token</c> = MD5(time + MD5(key)), lower case
    /// hexadecimal, as aaPanel's <c>get_sk</c> checks it.
    /// </summary>
    [Fact]
    public void Sign_WritesTheTimeAndTheTokenOfTheVendorScheme()
    {
        var endpoint = AaPanelEndpoint.TryCreate(ProviderHarness.Server())!;

        var fields = endpoint.Sign(ProviderHarness.Start).ToDictionary(pair => pair.Key, pair => pair.Value);

        Assert.Equal("1796040000", fields["request_time"]);
        Assert.Equal(FakeAaPanel.ExpectedToken("1796040000"), fields["request_token"]);
        Assert.Matches("^[0-9a-f]{32}$", fields["request_token"]);
    }

    /// <summary>MD5 is written the way Python's <c>hexdigest</c> writes it, checked against a known vector.</summary>
    [Fact]
    public void Md5Hex_MatchesTheKnownVector()
    {
        Assert.Equal("900150983cd24fb0d6963f7d28e17f72", AaPanelEndpoint.Md5Hex("abc"));
    }

    /// <summary>The action is named in the query of the route's address, and the address carries nothing else.</summary>
    [Fact]
    public void ActionUri_IsTheRouteWithTheActionInTheQuery()
    {
        var endpoint = AaPanelEndpoint.TryCreate(ProviderHarness.Server())!;

        var address = endpoint.ActionUri("site", "AddSite");

        Assert.Equal("https://panel.example.test:7800/site?action=AddSite", address.AbsoluteUri);
    }

    /// <summary>An IPv6 address is bracketed and a saved port is kept.</summary>
    [Fact]
    public void TryCreate_Ipv6AndSavedPort_BuildsTheAddress()
    {
        var server = ProviderHarness.Server() with { Hostname = "2001:db8::7", Port = 8888 };

        var endpoint = AaPanelEndpoint.TryCreate(server)!;

        Assert.Equal("https://[2001:db8::7]:8888/", endpoint.BaseAddress.AbsoluteUri);
    }

    /// <summary>A key with a control character or white space at its ends is not used.</summary>
    /// <param name="key">The saved key.</param>
    [Theory]
    [InlineData(" sample-key")]
    [InlineData("sample-key\n")]
    [InlineData("sam\u0001ple")]
    public void TryCreate_UnusableKey_IsNull(string key)
    {
        Assert.Null(AaPanelEndpoint.TryCreate(ProviderHarness.Server(key)));
    }
}
