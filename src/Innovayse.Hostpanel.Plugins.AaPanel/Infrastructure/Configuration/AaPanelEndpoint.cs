using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.AaPanel.Domain;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Infrastructure.Configuration;

/// <summary>
/// Where one aaPanel server answers and the key its requests are signed with. aaPanel's API has no user: every request
/// carries <c>request_time</c>, the time in Unix seconds, and <c>request_token</c>, the MD5 of that time followed by
/// the MD5 of the API key, both as lower case hexadecimal (<c>class/common.py</c>, <c>get_sk</c>). The key itself never
/// leaves the plugin, and neither it nor its MD5 appears in <see cref="ToString"/>.
/// </summary>
/// <remarks>
/// The panel checks the token only against the time sent with it and keeps no window and no record of used tokens, so a
/// captured signature stays valid; that is a limit of the vendor's scheme, which is why the plugin sends it only in the
/// body of a POST, never in an address, and only over the transport the host built for the saved server.
/// </remarks>
internal sealed class AaPanelEndpoint
{
    /// <summary>The MD5 of the API key as lower case hexadecimal, the only form of the key a signature needs. Secret.</summary>
    private readonly string _keyDigest;

    /// <summary>Initializes the endpoint.</summary>
    /// <param name="baseAddress">The address of the panel, ending at its root.</param>
    /// <param name="keyDigest">The MD5 of the API key. Secret.</param>
    private AaPanelEndpoint(Uri baseAddress, string keyDigest)
    {
        BaseAddress = baseAddress;
        _keyDigest = keyDigest;
    }

    /// <summary>Gets the address of the panel, ending at its root.</summary>
    public Uri BaseAddress { get; }

    /// <summary>Builds the endpoint of a server the host saved.</summary>
    /// <param name="server">
    /// The server: host name, optional port, the HTTPS setting and the API key in
    /// <see cref="PanelServerConnection.AccessHash"/>.
    /// </param>
    /// <returns>The endpoint, or <see langword="null"/> when the host name, the port or the key cannot be used.</returns>
    public static AaPanelEndpoint? TryCreate(PanelServerConnection server)
    {
        if (!AaPanelInputRules.IsSendable(server.AccessHash))
        {
            return null;
        }

        // The scheme, the port, the IPv6 brackets and the refusal of a host name that is not one all come from the SDK.
        Uri baseAddress;
        try
        {
            baseAddress = PanelServerAddress.BaseUri(server, AaPanelConnectionDefaults.Port);
        }
        catch (ArgumentException)
        {
            return null;
        }

        return new AaPanelEndpoint(baseAddress, Md5Hex(server.AccessHash));
    }

    /// <summary>Builds the address of an action.</summary>
    /// <param name="route">The route, such as <c>site</c>.</param>
    /// <param name="action">The action, such as <c>AddSite</c>.</param>
    /// <returns>The absolute address, <c>/{route}?action={action}</c> on the panel; it carries no secret.</returns>
    public Uri ActionUri(string route, string action)
    {
        return new UriBuilder(BaseAddress)
        {
            Path = "/" + route,
            Query = AaPanelFields.Action + "=" + Uri.EscapeDataString(action),
        }.Uri;
    }

    /// <summary>Signs a request made at a moment.</summary>
    /// <param name="now">The moment the request is made.</param>
    /// <returns>The two members every request body carries; the token is a secret.</returns>
    public IEnumerable<KeyValuePair<string, string>> Sign(DateTimeOffset now)
    {
        var time = now.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        yield return new KeyValuePair<string, string>(AaPanelFields.RequestTime, time);
        yield return new KeyValuePair<string, string>(AaPanelFields.RequestToken, Md5Hex(time + _keyDigest));
    }

    /// <summary>Describes the endpoint without its key, so a log line or an assertion cannot leak it.</summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return $"AaPanelEndpoint {{ BaseAddress = {BaseAddress}, Key = *** }}";
    }

    /// <summary>Hashes a text the way aaPanel's <c>public.md5</c> does: MD5 of its UTF-8 bytes, lower case hexadecimal.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The 32 character digest.</returns>
    [SuppressMessage(
        "Security",
        "CA5351:Do Not Use Broken Cryptographic Algorithms",
        Justification = "aaPanel's request signature is defined as MD5; the plugin cannot choose another algorithm.")]
    internal static string Md5Hex(string text)
    {
        return Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
    }
}
