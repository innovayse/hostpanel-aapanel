using System.Diagnostics.CodeAnalysis;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Domain;

/// <summary>
/// The rule for the user name of an account, which is the name of the website's FTP user on the panel. aaPanel refuses
/// an FTP user name with a character outside letters, digits and the underscore, or shorter than three characters;
/// Pure-FTPd, which keeps the users, caps a name at 32 characters. A name is checked before any request.
/// </summary>
internal static class AaPanelUsernames
{
    /// <summary>The fewest characters a user name may have.</summary>
    public const int MinLength = 3;

    /// <summary>The most characters a user name may have.</summary>
    public const int MaxLength = 32;

    /// <summary>Tells whether a user name is one aaPanel accepts for an FTP user.</summary>
    /// <param name="username">The name the host chose, or <see langword="null"/>.</param>
    /// <returns>
    /// <see langword="true"/> for <see cref="MinLength"/> to <see cref="MaxLength"/> ASCII letters, digits or
    /// underscores.
    /// </returns>
    public static bool IsValid([NotNullWhen(true)] string? username)
    {
        if (username is null || username.Length is < MinLength or > MaxLength)
        {
            return false;
        }

        foreach (var character in username)
        {
            if (!char.IsAsciiLetterOrDigit(character) && character != '_')
            {
                return false;
            }
        }

        return true;
    }
}
