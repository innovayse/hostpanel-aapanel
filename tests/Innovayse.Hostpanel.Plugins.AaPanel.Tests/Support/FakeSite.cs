namespace Innovayse.Hostpanel.Plugins.AaPanel.Tests.Support;

/// <summary>One website the fake panel holds, as a row of its <c>sites</c> table.</summary>
internal sealed class FakeSite
{
    /// <summary>Gets the id.</summary>
    public required long Id { get; init; }

    /// <summary>Gets the name, the primary domain.</summary>
    public required string Name { get; init; }

    /// <summary>Gets the root folder.</summary>
    public required string Path { get; init; }

    /// <summary>Gets or sets a value indicating whether the website is started.</summary>
    public bool Running { get; set; } = true;

    /// <summary>Gets or sets the PHP version code.</summary>
    public string PhpVersion { get; set; } = "82";

    /// <summary>Gets or sets the note.</summary>
    public string Note { get; set; } = string.Empty;
}
