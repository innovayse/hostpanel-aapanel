using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.AaPanel.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Domain;

/// <summary>
/// How aaPanel answered an action that returns a value: the value, or a refusal with its reason. <see cref="Outcome"/>
/// says which.
/// </summary>
/// <typeparam name="T">The kind of value an accepted answer carries.</typeparam>
internal sealed class AaPanelResult<T>
    where T : class
{
    /// <summary>The value of an accepted answer, or <see langword="null"/> for a refusal.</summary>
    private readonly T? _value;

    /// <summary>The reason of a refusal, or <see langword="null"/> for an accepted answer.</summary>
    private readonly PanelRefusalReason? _refusal;

    /// <summary>Initializes the result.</summary>
    /// <param name="outcome">The state of the answer.</param>
    /// <param name="value">The value, or <see langword="null"/> when the answer is not accepted.</param>
    /// <param name="refusal">The reason, or <see langword="null"/> when the answer is not a refusal.</param>
    private AaPanelResult(AaPanelOutcome outcome, T? value, PanelRefusalReason? refusal)
    {
        Outcome = outcome;
        _value = value;
        _refusal = refusal;
    }

    /// <summary>Gets the state of the answer.</summary>
    public AaPanelOutcome Outcome { get; }

    /// <summary>Gets why the panel refused.</summary>
    /// <exception cref="InvalidOperationException">The answer is not a refusal and has no reason.</exception>
    public PanelRefusalReason Refusal =>
        _refusal ?? throw new InvalidOperationException("An answer that is not refused has no reason.");

    /// <summary>Gets the value of an accepted answer.</summary>
    /// <exception cref="InvalidOperationException">The answer is a refusal and has no value.</exception>
    public T Value => _value ?? throw new InvalidOperationException("An answer that is not accepted has no value.");

    /// <summary>Builds the answer for a value the panel gave.</summary>
    /// <param name="value">The value.</param>
    /// <returns>An accepted result.</returns>
    public static AaPanelResult<T> Ok(T value)
    {
        return new AaPanelResult<T>(AaPanelOutcome.Accepted, value, null);
    }

    /// <summary>Builds the answer for a refusal.</summary>
    /// <param name="reason">Why the panel refused.</param>
    /// <returns>A refused result.</returns>
    public static AaPanelResult<T> Refuse(PanelRefusalReason reason)
    {
        return new AaPanelResult<T>(AaPanelOutcome.Refused, null, reason);
    }
}
