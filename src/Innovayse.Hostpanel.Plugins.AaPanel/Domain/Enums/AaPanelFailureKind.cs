namespace Innovayse.Hostpanel.Plugins.AaPanel.Domain.Enums;

/// <summary>
/// Why a call to the panel ended without an answer the plugin can act on, so a caller can tell a rejected key from a
/// panel that cannot be reached or does not speak its API. The values are written down: they never change.
/// </summary>
internal enum AaPanelFailureKind
{
    /// <summary>The panel answered an HTTP status that is a server error, or one its API never answers.</summary>
    UnexpectedStatus = 1,

    /// <summary>The panel did not accept the request signature: the saved key is not the panel's API key.</summary>
    CredentialsRejected = 2,

    /// <summary>The panel refused the address the request came from: it is not on the API's allow list.</summary>
    AddressNotAllowed = 3,

    /// <summary>
    /// The panel locked the API for the caller's address after 20 failed signatures in a row; the lock lasts one hour.
    /// </summary>
    LockedOut = 4,

    /// <summary>
    /// The panel answered with a redirect, which it does when its API is switched off or a request carries no
    /// signature; the redirect is not followed.
    /// </summary>
    ApiDisabled = 5,

    /// <summary>The answer is longer than the plugin reads.</summary>
    ResponseTooLarge = 6,

    /// <summary>
    /// The panel did not answer in time: the headers did not arrive before the transport's own timeout, or the body did
    /// not arrive within the time the plugin waits for it.
    /// </summary>
    TimedOut = 7,

    /// <summary>The answer is not the panel's JSON, or lacks a member the action is known to answer with.</summary>
    MalformedAnswer = 8,

    /// <summary>The panel refused an action with a sentence the plugin does not recognise as final.</summary>
    UnrecognisedRefusal = 9,

    /// <summary>
    /// The panel could not be reached, or the connection broke before the answer was complete, so the outcome of the
    /// call is unknown.
    /// </summary>
    TransportFailed = 10,

    /// <summary>The answer did not come from the panel the call was sent to, so it is not read.</summary>
    UnexpectedHost = 11,
}
