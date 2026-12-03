namespace Innovayse.Hostpanel.Plugins.AaPanel.Domain;

/// <summary>A website to create, with the FTP user that is the account's login. The password is a secret.</summary>
/// <param name="Domain">The primary domain, in lower case.</param>
/// <param name="Path">The website's root folder on the server.</param>
/// <param name="PhpVersion">The PHP version code.</param>
/// <param name="Note">The client reference, kept as the website's note.</param>
/// <param name="FtpUsername">The name of the FTP user.</param>
/// <param name="FtpPassword">The password of the FTP user. Secret.</param>
internal sealed record AaPanelNewSite(
    string Domain,
    string Path,
    string PhpVersion,
    string Note,
    string FtpUsername,
    string FtpPassword)
{
    /// <summary>Builds the website of an account in the default sites folder, in a folder named after its domain.</summary>
    /// <param name="reference">The account's reference.</param>
    /// <param name="phpVersion">The PHP version code.</param>
    /// <param name="note">The client reference.</param>
    /// <param name="password">The FTP password. Secret.</param>
    /// <returns>The website.</returns>
    public static AaPanelNewSite For(AaPanelAccountRef reference, string phpVersion, string note, string password)
    {
        return new AaPanelNewSite(
            reference.Domain,
            AaPanelConnectionDefaults.SitesRoot + "/" + reference.Domain,
            phpVersion,
            note,
            reference.Username,
            password);
    }

    /// <summary>Describes the website without the password, so a log line or an assertion cannot leak it.</summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return $"AaPanelNewSite {{ Domain = {Domain}, PhpVersion = {PhpVersion}, FtpUsername = {FtpUsername}, FtpPassword = *** }}";
    }
}
