using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.AaPanel.Domain;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Tests.Domain;

/// <summary>The value types and the classification of the panel's sentences.</summary>
public sealed class AaPanelValueTests
{
    /// <summary>A reference is <c>user@domain</c>, read back with the domain in lower case.</summary>
    [Fact]
    public void AccountRef_RoundTrips()
    {
        var reference = AaPanelAccountRef.TryParse("acme01@Example.TEST")!;

        Assert.Equal("acme01", reference.Username);
        Assert.Equal("example.test", reference.Domain);
        Assert.Equal("acme01@example.test", reference.Text);
    }

    /// <summary>Text that is not a reference this plugin hands out reads as none.</summary>
    /// <param name="text">The text.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("acme01")]
    [InlineData("acme01@a@example.test")]
    [InlineData("ab@example.test")]
    [InlineData("acme01@localhost")]
    public void AccountRef_NotAReference_IsNull(string? text)
    {
        Assert.Null(AaPanelAccountRef.TryParse(text));
    }

    /// <summary>A package name is a PHP version code of two or three digits.</summary>
    /// <param name="code">The name.</param>
    /// <param name="valid">Whether it is a code.</param>
    [Theory]
    [InlineData("82", true)]
    [InlineData("00", true)]
    [InlineData("8", false)]
    [InlineData("8.2", false)]
    [InlineData("starter", false)]
    [InlineData(null, false)]
    public void PhpVersions_IsCode(string? code, bool valid)
    {
        Assert.Equal(valid, AaPanelPhpVersions.IsCode(code));
    }

    /// <summary>The listing's text of a PHP version becomes its code; a custom connection has none.</summary>
    /// <param name="listed">The listed text.</param>
    /// <param name="code">The expected code.</param>
    [Theory]
    [InlineData("8.2", "82")]
    [InlineData("7.4", "74")]
    [InlineData("Static", "00")]
    [InlineData("Other", null)]
    [InlineData(null, null)]
    public void PhpVersions_FromListing(string? listed, string? code)
    {
        Assert.Equal(code, AaPanelPhpVersions.FromListing(listed));
    }

    /// <summary>The panel's known sentences map to the host's reasons.</summary>
    /// <param name="sentence">The sentence.</param>
    /// <param name="reason">The expected reason.</param>
    [Theory]
    [InlineData("Requested PHP version does NOT exist!", PanelRefusalReason.PackageUnknown)]
    [InlineData("The site you tried to add already exists!", PanelRefusalReason.DomainInvalid)]
    [InlineData("  the domain you tried to add already exists!  ", PanelRefusalReason.DomainInvalid)]
    [InlineData("User [acme01] exists!", PanelRefusalReason.UsernameInvalid)]
    [InlineData("Password must be at least [6] characters", PanelRefusalReason.PasswordRejected)]
    [InlineData("Please install the Pure-FTPd service in the software store first.", PanelRefusalReason.Other)]
    public void Refusals_ClassifyKnownSentences(string sentence, PanelRefusalReason reason)
    {
        Assert.Equal(reason, AaPanelRefusals.Classify(sentence));
    }

    /// <summary>An unknown or translated sentence is not classified, so the host retries instead of guessing.</summary>
    /// <param name="sentence">The sentence.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("您添加的站点已存在!")]
    [InlineData("Specified site does NOT exist")]
    public void Refusals_UnknownSentence_IsNull(string? sentence)
    {
        Assert.Null(AaPanelRefusals.Classify(sentence));
    }

    /// <summary>A refusal of a website id the panel does not hold is recognised as a missing website.</summary>
    [Fact]
    public void Refusals_SiteMissing_IsRecognised()
    {
        Assert.True(AaPanelRefusals.IsSiteMissing("Specified site does NOT exist"));
        Assert.False(AaPanelRefusals.IsSiteMissing("Site stopped"));
    }

    /// <summary>An account is complete only when the FTP user is linked to the website.</summary>
    [Fact]
    public void Account_IsCompleteOnlyWhenLinked()
    {
        var site = new AaPanelSite(3, "example.test", "/www/wwwroot/example.test", true, "82", "client-1");

        Assert.True(new AaPanelAccount(site, new AaPanelFtpUser(1, 3, "acme01")).IsComplete);
        Assert.False(new AaPanelAccount(site, new AaPanelFtpUser(1, 4, "acme01")).IsComplete);
        Assert.False(new AaPanelAccount(site, null).IsComplete);
        Assert.False(new AaPanelAccount(null, new AaPanelFtpUser(1, 3, "acme01")).IsComplete);
    }
}
