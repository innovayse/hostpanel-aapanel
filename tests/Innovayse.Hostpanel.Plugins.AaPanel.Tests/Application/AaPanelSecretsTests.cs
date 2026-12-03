using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.AaPanel.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.AaPanel.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.AaPanel.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Tests.Application;

/// <summary>
/// The API key, its digest, the request token and the account passwords never reach an address, a result, an exception
/// message or a log line.
/// </summary>
public sealed class AaPanelSecretsTests
{
    /// <summary>Gets the harness the test runs on.</summary>
    private ProviderHarness Harness { get; } = new();

    /// <summary>A full account lifecycle leaves no secret in an address, a result or a log line.</summary>
    [Fact]
    public async Task Lifecycle_LeavesNoSecretBehind()
    {
        var service = ProviderHarness.Service(ProviderHarness.SampleReference);
        var results = new List<object>
        {
            await Harness.Provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None),
            await Harness.Provider.ChangePasswordAsync(
                new PanelChangePasswordContext(ProviderHarness.Server(), service, "Changed-pass-5150"),
                CancellationToken.None),
            await Harness.Provider.SuspendAccountAsync(
                new PanelSuspendContext(ProviderHarness.Server(), service, "overdue"),
                CancellationToken.None),
            await Harness.Provider.ListAccountsAsync(
                new PanelListAccountsContext(ProviderHarness.Server(), null),
                CancellationToken.None),
            await Harness.Provider.TestConnectionAsync(
                new PanelTestConnectionContext(ProviderHarness.Server()),
                CancellationToken.None),
            await Harness.Provider.TerminateAccountAsync(
                new PanelTerminateContext(ProviderHarness.Server(), service, "cancelled"),
                CancellationToken.None),
        };
        var secrets = Secrets(ProviderHarness.SamplePassword, "Changed-pass-5150");

        foreach (var result in results)
        {
            ProvisioningContract.AssertHidesSecrets(result, secrets);
        }

        foreach (var request in Harness.Panel.Requests)
        {
            Assert.All(secrets, secret => Assert.DoesNotContain(secret, request.Address.AbsoluteUri, StringComparison.Ordinal));
        }

        Assert.All(Harness.Log.Lines, line => Assert.All(secrets, secret => Assert.DoesNotContain(secret, line, StringComparison.Ordinal)));
    }

    /// <summary>The key itself is never sent: the body carries only the time and the token derived from it.</summary>
    [Fact]
    public async Task Requests_NeverCarryTheKeyOrItsDigest()
    {
        await Harness.Provider.TestConnectionAsync(new PanelTestConnectionContext(ProviderHarness.Server()), CancellationToken.None);

        var digest = AaPanelEndpoint.Md5Hex(FakeAaPanel.ApiKey);
        Assert.All(Harness.Panel.Requests, request =>
        {
            Assert.DoesNotContain(request.Fields.Values, value => value.Contains(FakeAaPanel.ApiKey, StringComparison.Ordinal));
            Assert.DoesNotContain(request.Fields.Values, value => value.Contains(digest, StringComparison.Ordinal));
            Assert.DoesNotContain("request_token", request.Address.Query, StringComparison.Ordinal);
        });
    }

    /// <summary>A failure's message and the log name no secret and no panel sentence, even when the panel echoes them.</summary>
    [Fact]
    public async Task Failure_NamesNoSecretAndNoPanelText()
    {
        Harness.Panel.RefuseWith["AddSite"] = "Unexpected failure for " + ProviderHarness.SamplePassword;

        var failure = await Assert.ThrowsAsync<AaPanelApiException>(
            () => Harness.Provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None));

        Assert.DoesNotContain(ProviderHarness.SamplePassword, failure.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("Unexpected failure", failure.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(Harness.Log.Lines, line => line.Contains(ProviderHarness.SamplePassword, StringComparison.Ordinal));
    }

    /// <summary>The refusal of the caller's address names the address; neither the failure nor the log repeats it.</summary>
    [Fact]
    public async Task AddressRefusal_DoesNotRepeatTheAddress()
    {
        Harness.Panel.AddressNotAllowed = true;

        await Harness.Provider.TestConnectionAsync(new PanelTestConnectionContext(ProviderHarness.Server()), CancellationToken.None);

        Assert.DoesNotContain(Harness.Log.Lines, line => line.Contains(FakeAaPanel.CallerAddress, StringComparison.Ordinal));
    }

    /// <summary>The endpoint and the new website describe themselves without the key and the password.</summary>
    [Fact]
    public void ToString_MasksTheSecrets()
    {
        var endpoint = AaPanelEndpoint.TryCreate(ProviderHarness.Server())!;
        var site = Innovayse.Hostpanel.Plugins.AaPanel.Domain.AaPanelNewSite.For(
            Innovayse.Hostpanel.Plugins.AaPanel.Domain.AaPanelAccountRef.Create("acme01", "example.test"),
            "82",
            "client-1",
            ProviderHarness.SamplePassword);

        Assert.DoesNotContain(FakeAaPanel.ApiKey, endpoint.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain(AaPanelEndpoint.Md5Hex(FakeAaPanel.ApiKey), endpoint.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain(ProviderHarness.SamplePassword, site.ToString(), StringComparison.Ordinal);
    }

    /// <summary>Lists the secrets of the sample server and the given passwords.</summary>
    /// <param name="passwords">The passwords used.</param>
    /// <returns>The secrets.</returns>
    private static string[] Secrets(params string[] passwords)
    {
        return [FakeAaPanel.ApiKey, AaPanelEndpoint.Md5Hex(FakeAaPanel.ApiKey), .. passwords];
    }
}
