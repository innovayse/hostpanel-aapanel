using System.Diagnostics.CodeAnalysis;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Domain;

/// <summary>
/// The policy for every free text that is sent to the panel. All values travel in a form encoded body, and a value is
/// sent only when every character of it can be written there and read back unchanged. That rules out control
/// characters, lone surrogates and the two non-characters U+FFFE and U+FFFF, and leading or trailing white space, which
/// the panel strips from several fields so that the stored value would differ from the one sent. The stricter rules of
/// user names, passwords, domains and PHP versions live in their own classes.
/// </summary>
internal static class AaPanelInputRules
{
    /// <summary>The first non-character at the end of the Basic Multilingual Plane.</summary>
    private const char NonCharacterFffe = '￾';

    /// <summary>The second non-character at the end of the Basic Multilingual Plane.</summary>
    private const char NonCharacterFfff = '￿';

    /// <summary>Tells whether a value may be sent to the panel.</summary>
    /// <param name="value">The value, or <see langword="null"/>.</param>
    /// <returns>
    /// <see langword="false"/> for a missing or empty value, for one that starts or ends with white space, and for one
    /// that holds a control character, a lone surrogate, U+FFFE or U+FFFF.
    /// </returns>
    public static bool IsSendable([NotNullWhen(true)] string? value)
    {
        if (string.IsNullOrEmpty(value) || char.IsWhiteSpace(value[0]) || char.IsWhiteSpace(value[^1]))
        {
            return false;
        }

        for (var index = 0; index < value.Length; index++)
        {
            var character = value[index];
            if (char.IsControl(character) || character is NonCharacterFffe or NonCharacterFfff)
            {
                return false;
            }

            if (char.IsHighSurrogate(character))
            {
                // A high surrogate is valid only when a low one follows; the pair is then read as one character.
                if (index + 1 >= value.Length || !char.IsLowSurrogate(value[index + 1]))
                {
                    return false;
                }

                index++;
            }
            else if (char.IsLowSurrogate(character))
            {
                return false;
            }
        }

        return true;
    }
}
