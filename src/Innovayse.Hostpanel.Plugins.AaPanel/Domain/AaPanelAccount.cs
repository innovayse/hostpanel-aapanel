namespace Innovayse.Hostpanel.Plugins.AaPanel.Domain;

/// <summary>
/// What the panel holds under the two halves of a reference: the website of the domain and the FTP user of the name,
/// each <see langword="null"/> when the panel has none. They form an account only when the FTP user is linked to the
/// website.
/// </summary>
/// <param name="Site">The website of the domain, or <see langword="null"/>.</param>
/// <param name="FtpUser">The FTP user of the name, or <see langword="null"/>.</param>
internal sealed record AaPanelAccount(AaPanelSite? Site, AaPanelFtpUser? FtpUser)
{
    /// <summary>Gets a value indicating whether the FTP user exists and belongs to the website.</summary>
    public bool IsComplete => Site is not null && FtpUser is not null && FtpUser.SiteId == Site.Id;
}
