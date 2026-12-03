namespace Innovayse.Hostpanel.Plugins.AaPanel.Domain;

/// <summary>
/// One FTP user as aaPanel lists it. The panel also lists the user's password in clear text; the plugin never reads it.
/// </summary>
/// <param name="Id">The panel's id of the FTP user.</param>
/// <param name="SiteId">The id of the website the user belongs to, or 0 when it belongs to none.</param>
/// <param name="Name">The user name.</param>
internal sealed record AaPanelFtpUser(long Id, long SiteId, string Name);
