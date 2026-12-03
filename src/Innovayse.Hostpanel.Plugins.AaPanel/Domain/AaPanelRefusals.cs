using Hostpanel.Sdk.Plugins.Enums;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Domain;

/// <summary>
/// The refusal sentences aaPanel answers in <c>msg</c> with <c>status: false</c> that the plugin treats as final, each
/// against the reason the host is given. The sentences are the English texts of aaPanel's source (classes
/// <c>panelSite</c> and <c>ftp</c>). aaPanel translates them with the panel's interface language, so a panel set to
/// another language answers sentences that are not listed here; such a refusal is not recognised and the host retries
/// it instead of acting on a guess. A sentence is compared whole, ignoring case and the white space around it.
/// </summary>
internal static class AaPanelRefusals
{
    /// <summary>The sentence of <c>DeleteSite</c> for a website id the panel does not hold.</summary>
    public const string SiteMissing = "Specified site does NOT exist";

    /// <summary>The start of the sentence of <c>AddUser</c> for an FTP user name that is taken.</summary>
    private const string FtpUserTakenStart = "User [";

    /// <summary>The end of the sentence of <c>AddUser</c> for an FTP user name that is taken.</summary>
    private const string FtpUserTakenEnd = "] exists!";

    /// <summary>The start of the sentence of <c>AddSite</c> for a root folder inside a system folder.</summary>
    private const string SystemPathStart = "Please do not set the website root directory to the system main directory";

    /// <summary>The whole sentences the plugin knows, by the reason each one means.</summary>
    private static readonly Dictionary<string, PanelRefusalReason> Sentences = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Requested PHP version does NOT exist!"] = PanelRefusalReason.PackageUnknown,
        ["PHP version cannot be empty"] = PanelRefusalReason.PackageUnknown,
        ["The site you tried to add already exists!"] = PanelRefusalReason.DomainInvalid,
        ["The domain you tried to add already exists!"] = PanelRefusalReason.DomainInvalid,
        ["Format of primary domain is incorrect"] = PanelRefusalReason.DomainInvalid,
        ["Primary domain cannot be wildcard DNS record"] = PanelRefusalReason.DomainInvalid,
        ["Username cannot contain spaces"] = PanelRefusalReason.UsernameInvalid,
        ["Username is illegal, special characters are NOT allowed!"] = PanelRefusalReason.UsernameInvalid,
        ["Username is illegal, cannot be less than 3 characters!"] = PanelRefusalReason.UsernameInvalid,
        ["Password must be at least [6] characters"] = PanelRefusalReason.PasswordRejected,
        ["Please install the Pure-FTPd service in the software store first."] = PanelRefusalReason.Other,
        ["System critical directory cannot be used as site directory"] = PanelRefusalReason.Other,
        ["System critical directory cannot be used as FTP directory!"] = PanelRefusalReason.Other,
        ["Failed to add, write configuraton ERROR!"] = PanelRefusalReason.Other,
    };

    /// <summary>Picks the reason for a refusal sentence.</summary>
    /// <param name="sentence">The panel's <c>msg</c>, or <see langword="null"/> when it gave none.</param>
    /// <returns>The reason, or <see langword="null"/> when the sentence is not one the plugin knows.</returns>
    public static PanelRefusalReason? Classify(string? sentence)
    {
        var text = sentence?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        if (Sentences.TryGetValue(text, out var reason))
        {
            return reason;
        }

        if (text.StartsWith(FtpUserTakenStart, StringComparison.OrdinalIgnoreCase)
            && text.EndsWith(FtpUserTakenEnd, StringComparison.OrdinalIgnoreCase))
        {
            return PanelRefusalReason.UsernameInvalid;
        }

        return text.StartsWith(SystemPathStart, StringComparison.OrdinalIgnoreCase) ? PanelRefusalReason.Other : null;
    }

    /// <summary>Tells whether a refusal says the website is not on the panel.</summary>
    /// <param name="sentence">The panel's <c>msg</c>, or <see langword="null"/>.</param>
    /// <returns><see langword="true"/> for <see cref="SiteMissing"/>.</returns>
    public static bool IsSiteMissing(string? sentence)
    {
        return string.Equals(sentence?.Trim(), SiteMissing, StringComparison.OrdinalIgnoreCase);
    }
}
