using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.AaPanel.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.AaPanel.Domain;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Application;

/// <summary>
/// Reads what the panel holds under a reference, the one way every operation looks an account up, so they all apply the
/// same guard: an operation acts on a website only when the reference's FTP user exists and is linked to it. A domain
/// alone could name a website the operator made by hand or one of another customer.
/// </summary>
internal static class AaPanelAccountReader
{
    /// <summary>Reads the website of the domain and the FTP user of the name.</summary>
    /// <param name="api">The client of the server.</param>
    /// <param name="reference">The account's reference.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>What the panel holds; either half may be missing.</returns>
    public static async Task<AaPanelAccount> ReadAsync(IAaPanelApi api, AaPanelAccountRef reference, CancellationToken ct)
    {
        var site = await api.FindSiteAsync(reference.Domain, ct);
        var user = await api.FindFtpUserAsync(reference.Username, ct);
        return new AaPanelAccount(site, user);
    }

    /// <summary>Reads the account of a reference, and answers not found when the panel holds no such account.</summary>
    /// <param name="api">The client of the server.</param>
    /// <param name="reference">The account's reference.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The website and its FTP user, or <see langword="null"/> when they do not form an account.</returns>
    public static async Task<(AaPanelSite Site, AaPanelFtpUser User)?> FindAsync(
        IAaPanelApi api,
        AaPanelAccountRef reference,
        CancellationToken ct)
    {
        var account = await ReadAsync(api, reference, ct);
        if (account is { IsComplete: true, Site: { } site, FtpUser: { } user })
        {
            return (site, user);
        }

        return null;
    }

    /// <summary>Reads the reference of an operation's service.</summary>
    /// <param name="service">The service.</param>
    /// <returns>The reference, or <see langword="null"/> when the service holds none this plugin handed out.</returns>
    public static AaPanelAccountRef? ReferenceOf(PanelService service)
    {
        return AaPanelAccountRef.TryParse(service.ProvisioningRef);
    }
}
