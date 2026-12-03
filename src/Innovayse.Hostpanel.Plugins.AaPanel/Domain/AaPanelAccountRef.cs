namespace Innovayse.Hostpanel.Plugins.AaPanel.Domain;

/// <summary>
/// The provisioning reference of an account: the name of its FTP user and the domain of its website, written as
/// <c>user@domain</c>. aaPanel has no hosting users, so an account is one website and the FTP user created with it; the
/// website is found by its domain and the FTP user by its name, and the two belong together only when the FTP user is
/// linked to that website.
/// </summary>
/// <param name="Username">The name of the FTP user.</param>
/// <param name="Domain">The domain of the website, in lower case.</param>
internal sealed record AaPanelAccountRef(string Username, string Domain)
{
    /// <summary>The character between the user name and the domain.</summary>
    private const char Separator = '@';

    /// <summary>Gets the reference as the host stores it.</summary>
    public string Text => Username + Separator + Domain;

    /// <summary>Builds the reference of a new account.</summary>
    /// <param name="username">The FTP user name, which passed <see cref="AaPanelUsernames.IsValid"/>.</param>
    /// <param name="domain">The domain, which passed <see cref="AaPanelDomains.IsValid"/>.</param>
    /// <returns>The reference, with the domain in lower case as the panel stores it.</returns>
    public static AaPanelAccountRef Create(string username, string domain)
    {
        return new AaPanelAccountRef(username, domain.ToLowerInvariant());
    }

    /// <summary>Reads a reference the plugin handed out.</summary>
    /// <param name="text">The stored reference, or <see langword="null"/>.</param>
    /// <returns>
    /// The reference, or <see langword="null"/> when the text is not one: no single separator, or a user name or a
    /// domain that does not pass its rule.
    /// </returns>
    public static AaPanelAccountRef? TryParse(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        var at = text.IndexOf(Separator, StringComparison.Ordinal);
        if (at < 0 || at != text.LastIndexOf(Separator))
        {
            return null;
        }

        var username = text[..at];
        var domain = text[(at + 1)..];
        return AaPanelUsernames.IsValid(username) && AaPanelDomains.IsValid(domain)
            ? Create(username, domain)
            : null;
    }
}
