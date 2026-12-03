using Innovayse.Hostpanel.Plugins.AaPanel.Domain;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Tests.Domain;

/// <summary>The input rules checked before any request: user names, passwords, client references and input text.</summary>
public sealed class AaPanelRulesTests
{
    /// <summary>A user name is 3 to 32 letters, digits or underscores, as aaPanel's FTP users are.</summary>
    /// <param name="username">The user name.</param>
    /// <param name="valid">Whether it passes.</param>
    [Theory]
    [InlineData("acme01", true)]
    [InlineData("a_b", true)]
    [InlineData("ab", false)]
    [InlineData("acme-01", false)]
    [InlineData("acme 01", false)]
    [InlineData("abcdefghijabcdefghijabcdefghijab", true)]
    [InlineData("abcdefghijabcdefghijabcdefghijabc", false)]
    [InlineData(null, false)]
    public void Usernames_IsValid(string? username, bool valid)
    {
        Assert.Equal(valid, AaPanelUsernames.IsValid(username));
    }

    /// <summary>
    /// A password is 6 to 128 printable ASCII characters without a space, <c>$</c>, a back quote or a backslash, which
    /// aaPanel's shell here-document would expand.
    /// </summary>
    /// <param name="password">The password.</param>
    /// <param name="accepted">Whether it passes.</param>
    [Theory]
    [InlineData("Sample-pass-9154", true)]
    [InlineData("p@ss'w\"ord!#%&*()", true)]
    [InlineData("12345", false)]
    [InlineData("pass$word", false)]
    [InlineData("pass`word", false)]
    [InlineData("pass\\word", false)]
    [InlineData("pass word", false)]
    [InlineData("passwörd", false)]
    [InlineData("pass\nword", false)]
    [InlineData(null, false)]
    public void Passwords_IsAccepted(string? password, bool accepted)
    {
        Assert.Equal(accepted, AaPanelPasswords.IsAccepted(password));
    }

    /// <summary>A client reference reads back from a website note unchanged only with safe characters.</summary>
    /// <param name="reference">The reference.</param>
    /// <param name="valid">Whether it passes.</param>
    [Theory]
    [InlineData("client-1", true)]
    [InlineData("c.42_x", true)]
    [InlineData("client<1>", false)]
    [InlineData("client 1", false)]
    [InlineData("", false)]
    public void ClientReferences_IsValid(string reference, bool valid)
    {
        Assert.Equal(valid, AaPanelClientReferences.IsValid(reference));
    }

    /// <summary>Text with white space at its ends, a control character or a lone surrogate is not sent.</summary>
    /// <param name="value">The value.</param>
    /// <param name="sendable">Whether it passes.</param>
    [Theory]
    [InlineData("key-123", true)]
    [InlineData(" key", false)]
    [InlineData("key ", false)]
    [InlineData("ke\u0001y", false)]
    [InlineData("", false)]
    public void InputRules_IsSendable(string value, bool sendable)
    {
        Assert.Equal(sendable, AaPanelInputRules.IsSendable(value));
    }

    /// <summary>A lone surrogate is not sent: it cannot be encoded and read back unchanged.</summary>
    [Fact]
    public void InputRules_LoneSurrogate_IsNotSendable()
    {
        Assert.False(AaPanelInputRules.IsSendable("ke" + (char)0xD800 + "y"));
    }

    /// <summary>A domain is plain ASCII labels with at least one dot.</summary>
    /// <param name="domain">The domain.</param>
    /// <param name="valid">Whether it passes.</param>
    [Theory]
    [InlineData("example.test", true)]
    [InlineData("sub.example.test", true)]
    [InlineData("xn--bcher-kva.test", true)]
    [InlineData("localhost", false)]
    [InlineData("-bad.test", false)]
    [InlineData("bad_name.test", false)]
    [InlineData("*.example.test", false)]
    public void Domains_IsValid(string domain, bool valid)
    {
        Assert.Equal(valid, AaPanelDomains.IsValid(domain));
    }
}
