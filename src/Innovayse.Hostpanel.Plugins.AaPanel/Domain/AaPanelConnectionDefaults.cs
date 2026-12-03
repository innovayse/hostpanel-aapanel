namespace Innovayse.Hostpanel.Plugins.AaPanel.Domain;

/// <summary>The fixed values an aaPanel server is reached and provisioned with when the host saved nothing more specific.</summary>
internal static class AaPanelConnectionDefaults
{
    /// <summary>
    /// The port aaPanel answers on, the web interface and the API alike, unless the administrator moved it; the host
    /// never guesses a port for a plugin.
    /// </summary>
    public const int Port = 7800;

    /// <summary>
    /// The folder aaPanel creates websites in on a default installation. The website of an account is created in a
    /// folder of this one named after its domain.
    /// </summary>
    public const string SitesRoot = "/www/wwwroot";

    /// <summary>
    /// The most websites or FTP users one page of a listing asks for; a server with more is read page by page.
    /// </summary>
    public const int PageSize = 100;

    /// <summary>
    /// The most pages one listing reads before it stops, so a panel that never answers a short page cannot keep the
    /// plugin reading forever. With <see cref="PageSize"/> that is 100 000 rows.
    /// </summary>
    public const int MaxPages = 1000;
}
