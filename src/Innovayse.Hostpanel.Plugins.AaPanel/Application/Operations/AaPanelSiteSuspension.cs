using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.AaPanel.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.AaPanel.Domain;
using Innovayse.Hostpanel.Plugins.AaPanel.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Application.Operations;

/// <summary>
/// Suspends an account by stopping its website, and unsuspends it by starting the website again. aaPanel lists whether
/// a website is started, so a website already in the wanted state is answered as already done and nothing is sent. A
/// stopped website serves the panel's stop page; the FTP user is left as it is, because aaPanel's FTP switch is a
/// separate action the issue does not ask for.
/// </summary>
internal sealed class AaPanelSiteSuspension
{
    /// <summary>Moves the website to a state.</summary>
    /// <param name="api">The client of the server.</param>
    /// <param name="reference">The account's reference.</param>
    /// <param name="suspended"><see langword="true"/> to stop the website, <see langword="false"/> to start it.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c>, <c>AlreadyApplied</c>, <c>NotFound</c> or a refusal.</returns>
    public async Task<PanelActionResult> RunAsync(
        IAaPanelApi api,
        AaPanelAccountRef reference,
        bool suspended,
        CancellationToken ct)
    {
        if (await AaPanelAccountReader.FindAsync(api, reference, ct) is not { } account)
        {
            return PanelActionResult.NotFound();
        }

        if (account.Site.Running != suspended)
        {
            return PanelActionResult.AlreadyDone();
        }

        var changed = await api.SetSiteRunningAsync(account.Site, !suspended, ct);
        return changed.Outcome == AaPanelOutcome.Accepted
            ? PanelActionResult.Done()
            : PanelActionResult.Refused(changed.Refusal);
    }
}
