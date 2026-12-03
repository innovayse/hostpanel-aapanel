namespace Innovayse.Hostpanel.Plugins.AaPanel.Domain;

/// <summary>One website as aaPanel lists it.</summary>
/// <param name="Id">The panel's id of the website.</param>
/// <param name="Name">The website's name, which is its primary domain in lower case.</param>
/// <param name="Path">The website's root folder, or <see langword="null"/> when the listing did not say.</param>
/// <param name="Running"><see langword="true"/> when the website is started, <see langword="false"/> when it is stopped.</param>
/// <param name="PhpVersion">The PHP version code of the website, or <see langword="null"/> when the listing did not say.</param>
/// <param name="Note">The website's note, where the plugin keeps the client reference, or <see langword="null"/>.</param>
internal sealed record AaPanelSite(long Id, string Name, string? Path, bool Running, string? PhpVersion, string? Note);
