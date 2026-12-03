using Innovayse.Hostpanel.Plugins.AaPanel.Domain;
using Innovayse.Hostpanel.Plugins.AaPanel.Domain.Exceptions;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Application.Interfaces;

/// <summary>
/// The calls the plugin makes to one aaPanel server, in the plugin's own terms. A clear refusal of the panel comes back
/// as a refused result. A failure that leaves the outcome unknown or the server unusable (the panel could not be
/// reached, answered too slowly, answered from another host, answered a redirect or a server error, answered something
/// that is not its API, did not accept the signature or the caller's address, or refused with a sentence the plugin
/// does not recognise) is an <see cref="AaPanelApiException"/> whose kind says which. Every method can throw it.
/// </summary>
internal interface IAaPanelApi
{
    /// <summary>Reads the version of the panel; a signed read, so it also proves the key and the address are accepted.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The version, or <see langword="null"/> when the panel does not give one.</returns>
    Task<string?> ReadVersionAsync(CancellationToken ct);

    /// <summary>Looks up the website of a domain.</summary>
    /// <param name="domain">The domain, in lower case.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The website, or <see langword="null"/> when the panel holds none of that name.</returns>
    Task<AaPanelSite?> FindSiteAsync(string domain, CancellationToken ct);

    /// <summary>Looks up an FTP user by name.</summary>
    /// <param name="username">The user name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The user, or <see langword="null"/> when the panel holds none of that name.</returns>
    Task<AaPanelFtpUser?> FindFtpUserAsync(string username, CancellationToken ct);

    /// <summary>Lists every website of the panel's PHP website list.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The websites, oldest first.</returns>
    Task<IReadOnlyList<AaPanelSite>> ListSitesAsync(CancellationToken ct);

    /// <summary>Lists every FTP user of the panel.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The users, oldest first.</returns>
    Task<IReadOnlyList<AaPanelFtpUser>> ListFtpUsersAsync(CancellationToken ct);

    /// <summary>Lists the PHP versions installed on the server, <c>00</c> for a static website included.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The version codes.</returns>
    Task<IReadOnlyList<string>> ListPhpVersionsAsync(CancellationToken ct);

    /// <summary>Creates a website with its FTP user.</summary>
    /// <param name="site">The website to create.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The new website and whether its FTP user was created, or the reason the panel refused.</returns>
    Task<AaPanelResult<AaPanelCreatedSite>> CreateSiteAsync(AaPanelNewSite site, CancellationToken ct);

    /// <summary>Creates the FTP user of a website, in the website's folder.</summary>
    /// <param name="site">The website the user belongs to.</param>
    /// <param name="username">The user name.</param>
    /// <param name="password">The password. Secret.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted, or the reason the panel refused.</returns>
    Task<AaPanelResult> AddFtpUserAsync(AaPanelSite site, string username, string password, CancellationToken ct);

    /// <summary>Starts or stops a website.</summary>
    /// <param name="site">The website.</param>
    /// <param name="running"><see langword="true"/> to start it, <see langword="false"/> to stop it.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted, or the reason the panel refused.</returns>
    Task<AaPanelResult> SetSiteRunningAsync(AaPanelSite site, bool running, CancellationToken ct);

    /// <summary>Deletes a website with its FTP users, its database and its folder.</summary>
    /// <param name="site">The website.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted, also when the website was already gone, or the reason the panel refused.</returns>
    Task<AaPanelResult> DeleteSiteAsync(AaPanelSite site, CancellationToken ct);

    /// <summary>Sets the PHP version of a website.</summary>
    /// <param name="site">The website.</param>
    /// <param name="phpVersion">The version code, one the server has installed.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted, or the reason the panel refused.</returns>
    Task<AaPanelResult> SetPhpVersionAsync(AaPanelSite site, string phpVersion, CancellationToken ct);

    /// <summary>Sets the password of an FTP user.</summary>
    /// <param name="user">The FTP user.</param>
    /// <param name="password">The new password. Secret.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted, or the reason the panel refused.</returns>
    Task<AaPanelResult> SetFtpPasswordAsync(AaPanelFtpUser user, string password, CancellationToken ct);
}
