using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.AaPanel.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Tests.Application;

/// <summary>
/// The account name rules the host asks for before any provisioning: the same rules the create applies, answered without
/// contacting the panel.
/// </summary>
public sealed class AaPanelAccountRulesTests
{
    /// <summary>Gets the harness the test runs on.</summary>
    private ProviderHarness Harness { get; } = new();

    /// <summary>A user name and a domain the create accepts are accepted, and no request is sent.</summary>
    [Fact]
    public async Task CheckAccountNames_ValidNames_AreAcceptedWithoutARequest()
    {
        var check = await Harness.Provider.CheckAccountNamesAsync(
            new PanelAccountNamesContext(
                ProviderHarness.SampleUsername,
                ProviderHarness.SampleDomain,
                PanelAccountNameUse.NewAccount),
            CancellationToken.None);

        Assert.Equal(PanelAccountNamesCheck.Accepted, check);
        Assert.Empty(Harness.Panel.Requests);
    }

    /// <summary>
    /// A user name or a domain that could change a shell command, a path or the web server's configuration is refused, as
    /// the create refuses it.
    /// </summary>
    /// <param name="username">The user name.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="usernameAccepted">Whether the user name passes.</param>
    /// <param name="domainAccepted">Whether the domain passes.</param>
    [Theory]
    [InlineData("acme;rm", "example.test", false, true)]
    [InlineData("acme01\n", "example.test", false, true)]
    [InlineData("../acme", "example.test", false, true)]
    [InlineData("acme01", "example.test;reboot", true, false)]
    [InlineData("acme01", "../../etc", true, false)]
    [InlineData("acme01", "example.test\n", true, false)]
    [InlineData("acme01", "exa mple.test", true, false)]
    public async Task CheckAccountNames_UnsafeNames_AreRefused(
        string username,
        string domain,
        bool usernameAccepted,
        bool domainAccepted)
    {
        var check = await Harness.Provider.CheckAccountNamesAsync(
            new PanelAccountNamesContext(username, domain, PanelAccountNameUse.NewAccount),
            CancellationToken.None);

        Assert.Equal(new PanelAccountNamesCheck(usernameAccepted, domainAccepted), check);
        Assert.Empty(Harness.Panel.Requests);
    }

    /// <summary>A name the context does not carry is not checked and reads accepted.</summary>
    [Fact]
    public async Task CheckAccountNames_MissingNames_ReadAccepted()
    {
        var check = await Harness.Provider.CheckAccountNamesAsync(
            new PanelAccountNamesContext(null, null, PanelAccountNameUse.ExistingAccount),
            CancellationToken.None);

        Assert.Equal(PanelAccountNamesCheck.Accepted, check);
    }
}
