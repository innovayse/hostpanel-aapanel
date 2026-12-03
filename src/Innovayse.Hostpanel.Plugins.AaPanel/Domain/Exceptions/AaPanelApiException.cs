using Innovayse.Hostpanel.Plugins.AaPanel.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Domain.Exceptions;

/// <summary>
/// A call to aaPanel ended in a way that leaves the outcome unknown or the server unusable: the panel could not be
/// reached, answered too slowly, answered from another host, answered a server error or something that is not its
/// JSON API, did not accept the signature or the caller's address, or refused for a reason the plugin does not
/// recognise. The host treats the operation as unfinished and retries it. The message names the action and the HTTP
/// status and nothing else: no response body, no address, no key, no account name and no text of the transport's own
/// fault, which is never kept as an inner exception.
/// </summary>
internal sealed class AaPanelApiException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="AaPanelApiException"/> class.</summary>
    /// <param name="action">The panel action that was called, for example <c>AddSite</c>.</param>
    /// <param name="kind">Why the call failed.</param>
    /// <param name="httpStatus">The HTTP status the panel answered, or <see langword="null"/> when no answer arrived.</param>
    /// <param name="problem">What was wrong, in words that carry no panel text.</param>
    public AaPanelApiException(string action, AaPanelFailureKind kind, int? httpStatus, string problem)
        : base($"aaPanel {action} failed: {problem} (HTTP status {httpStatus?.ToString() ?? "none"}).")
    {
        Kind = kind;
    }

    /// <summary>Gets why the call failed.</summary>
    public AaPanelFailureKind Kind { get; }
}
