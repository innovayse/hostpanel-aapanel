using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.AaPanel.Application.Interfaces;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Application.Operations;

/// <summary>
/// Lists the packages of a server: the PHP versions installed on it, by their codes, with <c>00</c> for a static
/// website. aaPanel sets no limit on a website, so every limit is left empty.
/// </summary>
internal sealed class AaPanelPackageListing
{
    /// <summary>Lists the packages.</summary>
    /// <param name="api">The client of the server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The packages.</returns>
    public async Task<ValueResult<IReadOnlyList<PanelPackageDetails>, PanelRefusalReason>> RunAsync(
        IAaPanelApi api,
        CancellationToken ct)
    {
        var versions = await api.ListPhpVersionsAsync(ct);
        IReadOnlyList<PanelPackageDetails> packages = versions
            .Select(code => new PanelPackageDetails(code, null, null, null, null, null, null))
            .ToList();
        return ValueResult<IReadOnlyList<PanelPackageDetails>, PanelRefusalReason>.Done(packages);
    }
}
