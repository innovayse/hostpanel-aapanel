using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.AaPanel.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.AaPanel.Domain;
using Innovayse.Hostpanel.Plugins.AaPanel.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Application.Operations;

/// <summary>
/// Moves an account to another package, which on aaPanel is another PHP version of its website (see
/// <see cref="AaPanelPhpVersions"/>). A website already on the version is answered as already done.
/// </summary>
internal sealed class AaPanelPackageChange
{
    /// <summary>Sets the PHP version of the account's website.</summary>
    /// <param name="api">The client of the server.</param>
    /// <param name="reference">The account's reference.</param>
    /// <param name="phpVersion">The version code, which passed <see cref="AaPanelPhpVersions.IsCode"/>.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c>, <c>AlreadyApplied</c>, <c>NotFound</c> or a refusal.</returns>
    public async Task<PanelActionResult> RunAsync(
        IAaPanelApi api,
        AaPanelAccountRef reference,
        string phpVersion,
        CancellationToken ct)
    {
        if (await AaPanelAccountReader.FindAsync(api, reference, ct) is not { } account)
        {
            return PanelActionResult.NotFound();
        }

        if (string.Equals(account.Site.PhpVersion, phpVersion, StringComparison.Ordinal))
        {
            return PanelActionResult.AlreadyDone();
        }

        // aaPanel writes whatever version it is given into the web server's configuration without checking that it is
        // installed, which would break the website, so the version is checked here.
        var versions = await api.ListPhpVersionsAsync(ct);
        if (!versions.Contains(phpVersion, StringComparer.Ordinal))
        {
            return PanelActionResult.Refused(PanelRefusalReason.PackageUnknown);
        }

        var changed = await api.SetPhpVersionAsync(account.Site, phpVersion, ct);
        return changed.Outcome == AaPanelOutcome.Accepted
            ? PanelActionResult.Done()
            : PanelActionResult.Refused(changed.Refusal);
    }
}
