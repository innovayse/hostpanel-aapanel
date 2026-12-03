namespace Innovayse.Hostpanel.Plugins.AaPanel.Domain.Enums;

/// <summary>
/// The state of a call to the panel that reached an answer the plugin can act on. The values are written down: they
/// never change.
/// </summary>
internal enum AaPanelOutcome
{
    /// <summary>The panel carried the action out.</summary>
    Accepted = 1,

    /// <summary>The panel refused the action for a reason the plugin knows.</summary>
    Refused = 2,
}
