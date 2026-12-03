using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.AaPanel.Application;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Time.Testing;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Tests.Support;

/// <summary>
/// The provider wired the way the host wires it, with the real classes and only the outside faked: a fake panel behind
/// a fake transport, a clock the test controls and a recording logger. It also builds the contexts the tests send.
/// </summary>
internal sealed class ProviderHarness
{
    /// <summary>The password every sample create uses; synthetic.</summary>
    public const string SamplePassword = "Sample-pass-9154";

    /// <summary>The user name every sample create uses.</summary>
    public const string SampleUsername = "acme01";

    /// <summary>The domain every sample create uses.</summary>
    public const string SampleDomain = "example.test";

    /// <summary>The client reference every sample create uses.</summary>
    public const string SampleClientReference = "client-1";

    /// <summary>The reference the sample account has: its FTP user name, an at sign and its domain.</summary>
    public const string SampleReference = SampleUsername + "@" + SampleDomain;

    /// <summary>The moment the fake clock starts at, so every signature's time is known.</summary>
    public static readonly DateTimeOffset Start = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    /// <summary>Initializes the harness with an empty panel that has PHP 7.4 and 8.2 installed.</summary>
    public ProviderHarness()
    {
        Panel = new FakeAaPanel();
        Transport = new FakePanelTransport(Panel);
        Log = new RecordingLogger<AaPanelProvisioningProvider>();
        Clock = new FakeTimeProvider(Start);
        Provider = new AaPanelProvisioningProvider(new ConfigurationBuilder().Build(), Log, Transport, Clock);
    }

    /// <summary>Gets the fake panel.</summary>
    public FakeAaPanel Panel { get; }

    /// <summary>Gets the fake transport.</summary>
    public FakePanelTransport Transport { get; }

    /// <summary>Gets the logger the provider writes to.</summary>
    public RecordingLogger<AaPanelProvisioningProvider> Log { get; }

    /// <summary>Gets the clock the provider's signatures and deadlines run on.</summary>
    public FakeTimeProvider Clock { get; }

    /// <summary>Gets the provider under test.</summary>
    public AaPanelProvisioningProvider Provider { get; }

    /// <summary>Builds the saved server of the fake panel, reached over HTTPS on the default port.</summary>
    /// <param name="key">The API key to use; the fake accepts <see cref="FakeAaPanel.ApiKey"/>.</param>
    /// <returns>The server.</returns>
    public static PanelServerConnection Server(string? key = FakeAaPanel.ApiKey)
    {
        return new PanelServerConnection(7, "server-one", "panel.example.test", "192.0.2.10", null, true, null, key, null);
    }

    /// <summary>Builds the service of an operation.</summary>
    /// <param name="reference">The account's reference, or <see langword="null"/> for a create.</param>
    /// <returns>The service.</returns>
    public static PanelService Service(string? reference)
    {
        return new PanelService(42, reference);
    }

    /// <summary>Builds the context of an operation on one account.</summary>
    /// <param name="reference">The account's reference.</param>
    /// <returns>The context.</returns>
    public static PanelAccountContext Account(string reference = SampleReference)
    {
        return new PanelAccountContext(Server(), Service(reference));
    }

    /// <summary>Builds a create for the sample client.</summary>
    /// <param name="username">The user name the host chose.</param>
    /// <param name="package">The package name, a PHP version code.</param>
    /// <param name="domain">The primary domain of the account.</param>
    /// <param name="password">The initial password.</param>
    /// <param name="clientReference">The client reference.</param>
    /// <returns>The context.</returns>
    public static PanelCreateAccountContext Create(
        string username = SampleUsername,
        string package = "82",
        string domain = SampleDomain,
        string password = SamplePassword,
        string clientReference = SampleClientReference)
    {
        return new PanelCreateAccountContext(
            Server(),
            Service(null),
            new PanelClientRef(clientReference, "owner@example.test", "Sample Client"),
            new PanelPackage(package),
            domain,
            username,
            password);
    }

    /// <summary>Builds a provider that reaches the panel through another handler, on the same clock and log.</summary>
    /// <param name="handler">The handler every client of the provider talks to.</param>
    /// <returns>The provider.</returns>
    public AaPanelProvisioningProvider ProviderOver(HttpMessageHandler handler)
    {
        return new AaPanelProvisioningProvider(
            new ConfigurationBuilder().Build(),
            Log,
            new FakePanelTransport(handler),
            Clock);
    }
}
