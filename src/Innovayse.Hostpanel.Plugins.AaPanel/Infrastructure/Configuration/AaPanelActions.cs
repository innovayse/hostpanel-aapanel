namespace Innovayse.Hostpanel.Plugins.AaPanel.Infrastructure.Configuration;

/// <summary>
/// The routes and actions of aaPanel's API the plugin calls. A request goes to <c>/{route}?action={action}</c>; each
/// action is one the panel's route lists as callable (<c>BTPanel/__init__.py</c>), and each is a method of the class
/// named next to it in aaPanel's source.
/// </summary>
internal static class AaPanelActions
{
    /// <summary>The route of the system class (<c>class/system.py</c>).</summary>
    public const string SystemRoute = "system";

    /// <summary>The route of the data class (<c>class/data.py</c>), which reads the panel's tables page by page.</summary>
    public const string DataRoute = "data";

    /// <summary>The route of the website class (<c>class/panelSite.py</c>).</summary>
    public const string SiteRoute = "site";

    /// <summary>The route of the FTP class (<c>class/ftp.py</c>).</summary>
    public const string FtpRoute = "ftp";

    /// <summary>Reads the panel's figures, among them its version.</summary>
    public const string GetSystemTotal = "GetSystemTotal";

    /// <summary>Reads one page of a table of the panel, filtered by a search text.</summary>
    public const string GetData = "getData";

    /// <summary>Lists the PHP versions installed on the server.</summary>
    public const string GetPhpVersion = "GetPHPVersion";

    /// <summary>Creates a website, and with it an FTP user when asked.</summary>
    public const string AddSite = "AddSite";

    /// <summary>Deletes a website and, when asked, its FTP users, its databases and its folder.</summary>
    public const string DeleteSite = "DeleteSite";

    /// <summary>Starts a stopped website.</summary>
    public const string SiteStart = "SiteStart";

    /// <summary>Stops a website; the panel then serves its stop page in its place.</summary>
    public const string SiteStop = "SiteStop";

    /// <summary>Sets the PHP version of a website.</summary>
    public const string SetPhpVersion = "SetPHPVersion";

    /// <summary>Creates an FTP user.</summary>
    public const string AddFtpUser = "AddUser";

    /// <summary>Sets the password of an FTP user.</summary>
    public const string SetFtpPassword = "SetUserPassword";
}
