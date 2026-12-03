using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.AaPanel.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.AaPanel.Domain;
using Innovayse.Hostpanel.Plugins.AaPanel.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Application.Operations;

/// <summary>
/// Removes an account: the website with its FTP users, its database and its folder. An account that is not there is
/// the state a termination wants, so it is answered as already done.
/// </summary>
internal sealed class AaPanelAccountTermination
{
    /// <summary>Structured logger; it never receives a name or a panel sentence.</summary>
    private readonly ILogger _logger;

    /// <summary>Initializes a new instance of the <see cref="AaPanelAccountTermination"/> class.</summary>
    /// <param name="logger">Structured logger.</param>
    public AaPanelAccountTermination(ILogger logger)
    {
        _logger = logger;
    }

    /// <summary>Removes the account.</summary>
    /// <param name="api">The client of the server.</param>
    /// <param name="reference">The account's reference.</param>
    /// <param name="service">The service, for the log line.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c>, <c>AlreadyApplied</c> or a refusal.</returns>
    /// <remarks>
    /// A website of the domain without this reference's FTP user is not this account and is never deleted: it is
    /// answered as already gone, because the account the service held is.
    /// </remarks>
    public async Task<PanelActionResult> RunAsync(
        IAaPanelApi api,
        AaPanelAccountRef reference,
        PanelService service,
        CancellationToken ct)
    {
        if (await AaPanelAccountReader.FindAsync(api, reference, ct) is not { } account)
        {
            return PanelActionResult.AlreadyDone();
        }

        var deleted = await api.DeleteSiteAsync(account.Site, ct);
        if (deleted.Outcome == AaPanelOutcome.Accepted)
        {
            _logger.LogInformation("aaPanel account of service {ServiceId} terminated.", service.ServiceId);
            return PanelActionResult.Done();
        }

        return PanelActionResult.Refused(deleted.Refusal);
    }
}
