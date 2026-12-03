using System.Diagnostics.CodeAnalysis;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Domain;

/// <summary>
/// The rule for the client reference the plugin writes into the note (<c>ps</c>) of a website it creates. The note is
/// how a repeated create recognises a website it made itself whose FTP user is missing, so it must read back exactly as
/// it was sent: aaPanel escapes HTML characters in a note, and its search keeps only letters, digits, dots, underscores
/// and hyphens. A reference outside that set is refused before any request.
/// </summary>
internal static class AaPanelClientReferences
{
    /// <summary>The most characters a reference may have.</summary>
    public const int MaxLength = 64;

    /// <summary>Tells whether a client reference can be stored in a website note and read back unchanged.</summary>
    /// <param name="reference">The host's reference, or <see langword="null"/>.</param>
    /// <returns>
    /// <see langword="true"/> for 1 to <see cref="MaxLength"/> ASCII letters, digits, dots, underscores or hyphens.
    /// </returns>
    public static bool IsValid([NotNullWhen(true)] string? reference)
    {
        if (string.IsNullOrEmpty(reference) || reference.Length > MaxLength)
        {
            return false;
        }

        foreach (var character in reference)
        {
            if (!char.IsAsciiLetterOrDigit(character) && character is not ('.' or '_' or '-'))
            {
                return false;
            }
        }

        return true;
    }
}
