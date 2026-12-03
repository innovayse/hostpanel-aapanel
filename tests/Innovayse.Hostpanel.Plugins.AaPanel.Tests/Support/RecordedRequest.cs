namespace Innovayse.Hostpanel.Plugins.AaPanel.Tests.Support;

/// <summary>One request the plugin sent to the fake aaPanel, captured for assertions.</summary>
/// <param name="Method">The HTTP method.</param>
/// <param name="Address">The whole address, path and query included.</param>
/// <param name="Route">The route, the path without its slash.</param>
/// <param name="Action">The action named in the query.</param>
/// <param name="Fields">The form fields of the body.</param>
/// <param name="ContentType">The media type of the body, or <see langword="null"/> when there was none.</param>
internal sealed record RecordedRequest(
    HttpMethod Method,
    Uri Address,
    string Route,
    string Action,
    IReadOnlyDictionary<string, string> Fields,
    string? ContentType);
