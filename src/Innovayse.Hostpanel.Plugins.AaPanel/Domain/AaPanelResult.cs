using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.AaPanel.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Domain;

/// <summary>
/// How aaPanel answered an action that returns nothing: it did it, or it refused for a reason the plugin knows.
/// <see cref="Outcome"/> says which; the reason exists only for a refusal.
/// </summary>
internal sealed class AaPanelResult
{
    /// <summary>The reason of a refusal, or <see langword="null"/> for an accepted action.</summary>
    private readonly PanelRefusalReason? _refusal;

    /// <summary>Initializes the result.</summary>
    /// <param name="outcome">The state of the answer.</param>
    /// <param name="refusal">The reason, or <see langword="null"/> when the answer is not a refusal.</param>
    private AaPanelResult(AaPanelOutcome outcome, PanelRefusalReason? refusal)
    {
        Outcome = outcome;
        _refusal = refusal;
    }

    /// <summary>Gets the state of the answer.</summary>
    public AaPanelOutcome Outcome { get; }

    /// <summary>Gets why the panel refused.</summary>
    /// <exception cref="InvalidOperationException">The answer is not a refusal and has no reason.</exception>
    public PanelRefusalReason Refusal =>
        _refusal ?? throw new InvalidOperationException("An answer that is not refused has no reason.");

    /// <summary>Builds the answer for an accepted action.</summary>
    /// <returns>An accepted result.</returns>
    public static AaPanelResult Accept()
    {
        return new AaPanelResult(AaPanelOutcome.Accepted, null);
    }

    /// <summary>Builds the answer for a refused action.</summary>
    /// <param name="reason">Why the panel refused.</param>
    /// <returns>A refused result carrying the reason.</returns>
    public static AaPanelResult Refuse(PanelRefusalReason reason)
    {
        return new AaPanelResult(AaPanelOutcome.Refused, reason);
    }
}
