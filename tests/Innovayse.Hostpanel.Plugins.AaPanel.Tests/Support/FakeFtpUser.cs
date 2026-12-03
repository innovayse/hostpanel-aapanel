namespace Innovayse.Hostpanel.Plugins.AaPanel.Tests.Support;

/// <summary>One FTP user the fake panel holds, as a row of its <c>ftps</c> table, password included as aaPanel keeps it.</summary>
internal sealed class FakeFtpUser
{
    /// <summary>Gets the id.</summary>
    public required long Id { get; init; }

    /// <summary>Gets the id of the website the user belongs to.</summary>
    public required long SiteId { get; init; }

    /// <summary>Gets the user name.</summary>
    public required string Name { get; init; }

    /// <summary>Gets or sets the password, in clear text as the panel stores and lists it.</summary>
    public required string Password { get; set; }
}
