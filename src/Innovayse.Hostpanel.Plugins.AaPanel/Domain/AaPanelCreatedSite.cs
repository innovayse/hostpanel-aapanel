namespace Innovayse.Hostpanel.Plugins.AaPanel.Domain;

/// <summary>What aaPanel answered for a website it created.</summary>
/// <param name="SiteId">The id of the new website.</param>
/// <param name="FtpCreated">
/// <see langword="true"/> when the FTP user was created with it; aaPanel keeps the website when the FTP user fails.
/// </param>
internal sealed record AaPanelCreatedSite(long SiteId, bool FtpCreated);
