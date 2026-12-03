using System.Diagnostics.CodeAnalysis;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Domain;

/// <summary>
/// The rule for the password of an account, which is the password of the website's FTP user. aaPanel refuses fewer
/// than six characters and strips white space from both ends. It also hands the password to <c>pure-pw</c> inside an
/// unquoted shell here-document, where the shell expands <c>$</c>, the back quote and the backslash, so a password with
/// one of them would be stored as something else, or run as a command on the server. Such a password is refused before
/// any request, as is any character outside printable ASCII, which the shell may not pass through unchanged.
/// </summary>
internal static class AaPanelPasswords
{
    /// <summary>The fewest characters aaPanel accepts.</summary>
    public const int MinLength = 6;

    /// <summary>The most characters the plugin sends; a longer value is not a password a client types.</summary>
    public const int MaxLength = 128;

    /// <summary>The first printable ASCII character after the space.</summary>
    private const char FirstPrintable = '!';

    /// <summary>The last printable ASCII character.</summary>
    private const char LastPrintable = '~';

    /// <summary>The characters a shell here-document expands, which a password must not hold.</summary>
    private const string ShellExpanded = "$`\\";

    /// <summary>Tells whether a password can be set on an aaPanel FTP user exactly as given.</summary>
    /// <param name="password">The password, or <see langword="null"/>. Secret.</param>
    /// <returns>
    /// <see langword="true"/> for <see cref="MinLength"/> to <see cref="MaxLength"/> printable ASCII characters without
    /// a space, <c>$</c>, a back quote or a backslash.
    /// </returns>
    public static bool IsAccepted([NotNullWhen(true)] string? password)
    {
        if (password is null || password.Length is < MinLength or > MaxLength)
        {
            return false;
        }

        foreach (var character in password)
        {
            if (character is < FirstPrintable or > LastPrintable || ShellExpanded.Contains(character))
            {
                return false;
            }
        }

        return true;
    }
}
