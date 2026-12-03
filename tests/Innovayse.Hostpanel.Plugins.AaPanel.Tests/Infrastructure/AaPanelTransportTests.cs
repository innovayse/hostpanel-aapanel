using System.Net;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.AaPanel.Domain.Enums;
using Innovayse.Hostpanel.Plugins.AaPanel.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.AaPanel.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Tests.Infrastructure;

/// <summary>What goes over the wire: signed form POSTs, one client per operation, and the failures of the transport.</summary>
public sealed class AaPanelTransportTests
{
    /// <summary>Gets the harness the test runs on.</summary>
    private ProviderHarness Harness { get; } = new();

    /// <summary>Every request is a form POST signed with the time of the clock.</summary>
    [Fact]
    public async Task Requests_AreSignedFormPosts()
    {
        Harness.Panel.AddAccount();

        await Harness.Provider.SuspendAccountAsync(
            new PanelSuspendContext(ProviderHarness.Server(), ProviderHarness.Service(ProviderHarness.SampleReference), "overdue"),
            CancellationToken.None);

        Assert.NotEmpty(Harness.Panel.Requests);
        Assert.All(Harness.Panel.Requests, request =>
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("application/x-www-form-urlencoded", request.ContentType);
            Assert.Equal("1796040000", request.Fields["request_time"]);
            Assert.Equal(FakeAaPanel.ExpectedToken("1796040000"), request.Fields["request_token"]);
        });
    }

    /// <summary>Each operation uses a client of its own and disposes it.</summary>
    [Fact]
    public async Task Operation_DisposesItsClient()
    {
        await Harness.Provider.TestConnectionAsync(new PanelTestConnectionContext(ProviderHarness.Server()), CancellationToken.None);

        var client = Assert.Single(Harness.Transport.Clients);
        Assert.Throws<ObjectDisposedException>(() => client.CancelPendingRequests());
    }

    /// <summary>A redirect is not followed: it is the panel's answer for a switched off API.</summary>
    [Fact]
    public async Task Redirect_IsNotFollowedAndIsApiDisabled()
    {
        Harness.Panel.AddAccount();
        Harness.Panel.ApiSwitchedOff = true;

        var failure = await Assert.ThrowsAsync<AaPanelApiException>(
            () => Harness.Provider.UnsuspendAccountAsync(ProviderHarness.Account(), CancellationToken.None));

        Assert.Equal(AaPanelFailureKind.ApiDisabled, failure.Kind);
        Assert.Single(Harness.Panel.Requests);
    }

    /// <summary>A status the API never answers is an unexpected status, and nothing of the body is reported.</summary>
    [Fact]
    public async Task ServerError_IsUnexpectedStatus()
    {
        Harness.Panel.ForcedStatus = HttpStatusCode.BadGateway;
        Harness.Panel.ForcedBody = "upstream panel.example.test failed";

        var failure = await Assert.ThrowsAsync<AaPanelApiException>(
            () => Harness.Provider.UnsuspendAccountAsync(ProviderHarness.Account(), CancellationToken.None));

        Assert.Equal(AaPanelFailureKind.UnexpectedStatus, failure.Kind);
        Assert.DoesNotContain("upstream", failure.Message, StringComparison.Ordinal);
    }

    /// <summary>A timeout is a failure the host retries, never a success.</summary>
    [Fact]
    public async Task Timeout_IsTimedOut()
    {
        Harness.Panel.ApplyThenTimeOut.Add("getData");

        var failure = await Assert.ThrowsAsync<AaPanelApiException>(
            () => Harness.Provider.UnsuspendAccountAsync(ProviderHarness.Account(), CancellationToken.None));

        Assert.Equal(AaPanelFailureKind.TimedOut, failure.Kind);
    }

    /// <summary>A cancellation the host asked for propagates as a cancellation.</summary>
    [Fact]
    public async Task Cancellation_Propagates()
    {
        using var source = new CancellationTokenSource();
        await source.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => Harness.Provider.TestConnectionAsync(new PanelTestConnectionContext(ProviderHarness.Server()), source.Token));
    }
}
