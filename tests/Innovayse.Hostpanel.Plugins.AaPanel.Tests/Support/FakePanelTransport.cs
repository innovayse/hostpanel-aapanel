using Hostpanel.Sdk.Plugins.Provisioning;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Tests.Support;

/// <summary>
/// The fake of the host's transport: it hands the plugin a client that talks to the fake panel and keeps every client
/// it created and every server it was asked for, so a test can count them, tell whether one was disposed, and prove the
/// plugin asked for the client of the server (which is where the host applies the operator's certificate setting).
/// </summary>
internal sealed class FakePanelTransport : IPanelTransport
{
    /// <summary>The handler every client talks to.</summary>
    private readonly HttpMessageHandler _panel;

    /// <summary>Initializes the transport.</summary>
    /// <param name="panel">The handler every client talks to.</param>
    public FakePanelTransport(HttpMessageHandler panel)
    {
        _panel = panel;
    }

    /// <summary>Gets every client the transport created, in order.</summary>
    public List<HttpClient> Clients { get; } = [];

    /// <summary>Gets every server a client was asked for, in order.</summary>
    public List<PanelServerConnection> Servers { get; } = [];

    /// <summary>Gets how many clients the plugin asked for without naming a server.</summary>
    public int ClientsWithoutServer { get; private set; }

    /// <inheritdoc/>
    public HttpClient CreateClient()
    {
        ClientsWithoutServer++;
        return NewClient();
    }

    /// <inheritdoc/>
    public HttpClient CreateClient(PanelServerConnection server)
    {
        Servers.Add(server);
        return NewClient();
    }

    /// <summary>Creates a client on the shared handler.</summary>
    /// <returns>The client.</returns>
    private HttpClient NewClient()
    {
        // The handler is the test's, shared by every client, so a client must not dispose it.
        var client = new HttpClient(_panel, disposeHandler: false);
        Clients.Add(client);
        return client;
    }
}
