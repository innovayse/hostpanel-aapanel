using System.Text.Json;
using System.Text.Json.Serialization;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Manifest;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.AaPanel.Application;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Tests;

/// <summary>The shipped <c>plugin.json</c>: it must read as the SDK's manifest and agree with the code.</summary>
public sealed class PluginManifestTests
{
    /// <summary>Reads the manifest the way the SDK types describe it: camelCase names, enum names in any case.</summary>
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    /// <summary>The manifest declares version 2, a provisioning plugin owned by Innovayse, and the id the provider names.</summary>
    [Fact]
    public void Manifest_DeclaresAV2ProvisioningPlugin()
    {
        var manifest = Load();

        Assert.Equal(2, manifest.ManifestVersion);
        Assert.Equal(PluginType.Provisioning, manifest.Type);
        Assert.Equal(AaPanelProvisioningProvider.PluginId, manifest.Id);
        Assert.Matches("^[a-z0-9-]{1,64}$", manifest.Id);
        Assert.Equal("Innovayse", manifest.Author);
        Assert.Equal("1.0", manifest.SdkVersion);
        Assert.True(manifest.ShowInIntegrations);
    }

    /// <summary>
    /// The manifest promises the panel capability and the package listing and the account name rules, all of which the provider implements, and
    /// not the login details, which aaPanel cannot give; it lists a well formed server module.
    /// </summary>
    [Fact]
    public void Manifest_DeclaresThePanelCapabilitiesAndAServerModule()
    {
        var manifest = Load();

        Assert.Equal(
            new[]
            {
                PluginCapabilities.ProvisioningPanel,
                PluginCapabilities.ProvisioningPanelPackages,
                PluginCapabilities.ProvisioningPanelAccountRules,
            },
            manifest.Capabilities.ToArray());
        Assert.True(typeof(IProvisioningPanelPackagesPlugin).IsAssignableFrom(typeof(AaPanelProvisioningProvider)));
        Assert.True(typeof(IProvisioningPanelAccountRulesPlugin).IsAssignableFrom(typeof(AaPanelProvisioningProvider)));
        Assert.False(typeof(IProvisioningPanelLoginPlugin).IsAssignableFrom(typeof(AaPanelProvisioningProvider)));
        Assert.Equal(new[] { "aapanel" }, manifest.ServerModules.ToArray());
        Assert.Empty(PluginServerModules.Validate(manifest.ServerModules));
    }

    /// <summary>The entry point names the provider class, and that class implements the panel contract.</summary>
    [Fact]
    public void Manifest_EntryPointIsThePanelProvider()
    {
        var type = typeof(AaPanelProvisioningProvider).Assembly.GetType(Load().EntryPoint);

        Assert.Equal(typeof(AaPanelProvisioningProvider), type);
        Assert.True(typeof(IProvisioningPanelPlugin).IsAssignableFrom(type));
    }

    /// <summary>The provider has the one public constructor the host activates, with the configuration and the transport.</summary>
    [Fact]
    public void Provider_HasOnePublicConstructorThatTakesTheConfigurationAndTheTransport()
    {
        var constructor = Assert.Single(typeof(AaPanelProvisioningProvider).GetConstructors());

        Assert.Contains(constructor.GetParameters(), parameter => parameter.ParameterType.Name == "IConfiguration");
        Assert.Contains(constructor.GetParameters(), parameter => parameter.ParameterType == typeof(IPanelTransport));
    }

    /// <summary>The plugin declares no setting: the key arrives with the server record, which the host stores encrypted.</summary>
    [Fact]
    public void Manifest_DeclaresNoSettings()
    {
        Assert.Empty(Load().GetSettings());
    }

    /// <summary>The manifest version equals the assembly version, so a release cannot ship a stale manifest.</summary>
    [Fact]
    public void Manifest_VersionMatchesTheAssembly()
    {
        var assemblyVersion = typeof(AaPanelProvisioningProvider).Assembly.GetName().Version!;

        var trimmed = new Version(assemblyVersion.Major, assemblyVersion.Minor, assemblyVersion.Build);

        Assert.Equal(Version.Parse(Load().Version), trimmed);
    }

    /// <summary>The plugin compiles against the SDK major the host requires.</summary>
    [Fact]
    public void Plugin_IsBuiltAgainstSdkThree()
    {
        var references = typeof(AaPanelProvisioningProvider).Assembly.GetReferencedAssemblies();
        var sdk = references.Single(name => name.Name == "Hostpanel.Sdk");

        Assert.Equal(3, sdk.Version!.Major);
    }

    /// <summary>
    /// The plugin answers <c>CredentialsMissing</c> and implements the account name rules (SDK 3.19.0), so it needs a host
    /// of 0.12.0 or later, the first release that ships SDK 3.19.0.
    /// </summary>
    [Fact]
    public void Manifest_MinHostVersion_IsTheFirstHostThatShipsTheSdkMembersTheCodeCalls()
    {
        Assert.Equal("0.12.0", Load().MinHostVersion);
    }

    /// <summary>Loads the manifest copied next to the test assembly.</summary>
    /// <returns>The manifest.</returns>
    private static PluginManifest Load()
    {
        var text = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "plugin.json"));
        return JsonSerializer.Deserialize<PluginManifest>(text, Options)!;
    }
}
