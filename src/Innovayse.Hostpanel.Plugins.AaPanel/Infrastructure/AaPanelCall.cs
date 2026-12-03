namespace Innovayse.Hostpanel.Plugins.AaPanel.Infrastructure;

/// <summary>One action to send to aaPanel.</summary>
/// <param name="Route">The route, such as <c>site</c>.</param>
/// <param name="Action">The action, such as <c>AddSite</c>.</param>
/// <param name="Arguments">The form fields besides the signature.</param>
internal sealed record AaPanelCall(string Route, string Action, IReadOnlyList<KeyValuePair<string, string>> Arguments)
{
    /// <summary>Gets the action as the log names it, <c>route/action</c>.</summary>
    public string Name => Route + "/" + Action;
}
