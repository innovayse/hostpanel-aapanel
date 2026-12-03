using System.Text.Json;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Infrastructure.Dtos;

/// <summary>
/// One answer of aaPanel as it arrived: its HTTP status and its JSON. aaPanel answers an object, a list or a bare
/// value depending on the action; <see cref="AaPanelReplyReader"/> is the one place that knows which.
/// </summary>
/// <param name="HttpStatus">The HTTP status of the answer.</param>
/// <param name="Root">The parsed body, detached from the document it was read from.</param>
internal sealed record AaPanelReply(int HttpStatus, JsonElement Root);
