using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.AaPanel.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.AaPanel.Domain;
using Innovayse.Hostpanel.Plugins.AaPanel.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Application.Operations;

/// <summary>
/// Sets the password of an account, which is the password of the website's FTP user: aaPanel has no login of its own
/// for a hosting client. Setting the same password again is harmless, so a repeat simply sets it again.
/// </summary>
internal sealed class AaPanelPasswordChange
{
    /// <summary>Sets the password.</summary>
    /// <param name="api">The client of the server.</param>
    /// <param name="reference">The account's reference.</param>
    /// <param name="password">The new password, which passed <see cref="AaPanelPasswords.IsAccepted"/>. Secret.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c>, <c>NotFound</c> or a refusal.</returns>
    public async Task<PanelActionResult> RunAsync(
        IAaPanelApi api,
        AaPanelAccountRef reference,
        string password,
        CancellationToken ct)
    {
        if (await AaPanelAccountReader.FindAsync(api, reference, ct) is not { } account)
        {
            return PanelActionResult.NotFound();
        }

        var changed = await api.SetFtpPasswordAsync(account.User, password, ct);
        return changed.Outcome == AaPanelOutcome.Accepted
            ? PanelActionResult.Done()
            : PanelActionResult.Refused(changed.Refusal);
    }
}
