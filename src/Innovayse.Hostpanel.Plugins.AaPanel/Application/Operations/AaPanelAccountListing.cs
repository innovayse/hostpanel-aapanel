using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.AaPanel.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.AaPanel.Domain;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Application.Operations;

/// <summary>
/// Lists the accounts of a server so the host can link an existing one to a service: every FTP user linked to a
/// website of the panel's PHP website list, as the reference <c>user@domain</c>, with the website's state and PHP
/// version. aaPanel's listing has no cursor that stays stable while websites are added, so the plugin reads every page
/// itself and answers one page with no next cursor.
/// </summary>
internal sealed class AaPanelAccountListing
{
    /// <summary>Lists the accounts.</summary>
    /// <param name="api">The client of the server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Every account, in the order of the FTP users.</returns>
    /// <remarks>
    /// A website without an FTP user has no reference this plugin could hand out and is not listed. A website with more
    /// than one FTP user is listed once for each of them, because each is a valid reference to the same website. An FTP
    /// user whose name or website's domain does not pass the plugin's rules is left out, because a reference built from
    /// it could not be read back.
    /// </remarks>
    public async Task<PanelAccountListResult> RunAsync(IAaPanelApi api, CancellationToken ct)
    {
        var sites = (await api.ListSitesAsync(ct)).ToDictionary(site => site.Id);
        var users = await api.ListFtpUsersAsync(ct);
        var accounts = new List<PanelAccount>();
        foreach (var user in users)
        {
            if (!sites.TryGetValue(user.SiteId, out var site)
                || !AaPanelUsernames.IsValid(user.Name)
                || !AaPanelDomains.IsValid(site.Name))
            {
                continue;
            }

            accounts.Add(new PanelAccount(
                AaPanelAccountRef.Create(user.Name, site.Name).Text,
                site.Name,
                site.Running ? PanelAccountStatus.Active : PanelAccountStatus.Suspended,
                site.PhpVersion,
                null));
        }

        return PanelAccountListResult.Page(accounts, null);
    }
}
