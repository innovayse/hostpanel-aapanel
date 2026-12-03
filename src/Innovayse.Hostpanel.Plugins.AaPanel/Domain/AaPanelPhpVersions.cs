using System.Diagnostics.CodeAnalysis;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Domain;

/// <summary>
/// The PHP version a website runs, which is what this plugin offers as the package of an account: aaPanel has no
/// hosting packages, plans or quotas, and the PHP version is the one setting of a website its API both lists and
/// changes. A version is written the way aaPanel writes it, its major and minor digits without the dot
/// (<c>82</c> for PHP 8.2), and <c>00</c> is a static website without PHP.
/// </summary>
internal static class AaPanelPhpVersions
{
    /// <summary>The code of a static website, which runs no PHP.</summary>
    public const string Static = "00";

    /// <summary>The word the website listing writes for a static website.</summary>
    private const string StaticWord = "Static";

    /// <summary>The fewest digits of a code.</summary>
    private const int MinLength = 2;

    /// <summary>The most digits of a code.</summary>
    private const int MaxLength = 3;

    /// <summary>Tells whether a package name is a PHP version code.</summary>
    /// <param name="code">The package name, or <see langword="null"/>.</param>
    /// <returns><see langword="true"/> for two or three ASCII digits.</returns>
    public static bool IsCode([NotNullWhen(true)] string? code)
    {
        if (code is null || code.Length is < MinLength or > MaxLength)
        {
            return false;
        }

        foreach (var character in code)
        {
            if (!char.IsAsciiDigit(character))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Reads the PHP version the website listing reports, which writes <c>8.2</c> for PHP 8.2, <c>Static</c> for a
    /// website without PHP and <c>Other</c> for a custom PHP connection.
    /// </summary>
    /// <param name="listed">The listed text, or <see langword="null"/> when the listing gave none.</param>
    /// <returns>The code, or <see langword="null"/> for a custom connection, a missing value or text it does not know.</returns>
    public static string? FromListing(string? listed)
    {
        if (string.Equals(listed, StaticWord, StringComparison.OrdinalIgnoreCase))
        {
            return Static;
        }

        if (listed is null)
        {
            return null;
        }

        var code = listed.Replace(".", string.Empty, StringComparison.Ordinal);
        return IsCode(code) ? code : null;
    }
}
