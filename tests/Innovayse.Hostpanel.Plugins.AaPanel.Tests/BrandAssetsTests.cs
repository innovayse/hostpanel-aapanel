using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Innovayse.Hostpanel.Plugins.AaPanel.Tests;

/// <summary>The aaPanel logo is the vendor's own, unaltered, wherever the repository shows it, and the listing images exist.</summary>
public sealed partial class BrandAssetsTests
{
    /// <summary>The SHA-256 of the vendor's wordmark file, <c>https://www.aapanel.com/forum/assets/logo-kr3kouky.png</c>.</summary>
    private const string LogoDigest = "3f78bc349cce608ead5b76618c5955316aff2ff8142596227c3ad435aeca085a";

    /// <summary>
    /// The SHA-256 of the icon file: the 48 by 48 frame of the vendor's <c>https://www.aapanel.com/favicon.ico</c>,
    /// extracted pixel for pixel and saved as PNG.
    /// </summary>
    private const string IconDigest = "85ac9401365054358f1bd3201a2012979a05ea31138719b963831131f9b6ff0c";

    /// <summary>The design sources that show the logo.</summary>
    private static readonly string[] DesignSources =
    [
        "aapanel-cover.svg",
        "aapanel-1-hero.svg",
        "aapanel-2-settings.svg",
        "aapanel-3-accounts.svg",
    ];

    /// <summary>Finds the embedded images of an SVG: a base64 PNG data URI in an <c>href</c>.</summary>
    /// <returns>The pattern; group 1 is the base64 text.</returns>
    [GeneratedRegex("href=\"data:image/png;base64,([A-Za-z0-9+/=]+)\"", RegexOptions.CultureInvariant)]
    private static partial Regex EmbeddedPng();

    /// <summary>Finds the repository root: the nearest folder above the test output that holds a solution file.</summary>
    /// <returns>The repository root folder.</returns>
    private static string RepositoryRoot()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && folder.GetFiles("*.sln").Length == 0)
        {
            folder = folder.Parent;
        }

        return folder?.FullName
            ?? throw new InvalidOperationException("The repository root was not found above the test output.");
    }

    /// <summary>Hashes bytes.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns>The lower case hexadecimal SHA-256.</returns>
    private static string Digest(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    /// <summary>The icon is the vendor's favicon frame, a square PNG of at least 32 pixels, and the manifest names it.</summary>
    [Fact]
    public void Icon_TheFile_IsTheVendorFaviconAndASquarePng()
    {
        var root = RepositoryRoot();
        var project = Path.Combine(root, "src", "Innovayse.Hostpanel.Plugins.AaPanel");
        Assert.Contains("\"icon\": \"assets/icon.png\"", File.ReadAllText(Path.Combine(project, "plugin.json")), StringComparison.Ordinal);

        var bytes = File.ReadAllBytes(Path.Combine(project, "assets", "icon.png"));
        Assert.Equal(IconDigest, Digest(bytes));
        byte[] signature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        Assert.Equal(signature, bytes[..signature.Length]);
        var width = BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16, 4));
        var height = BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20, 4));
        Assert.Equal(width, height);
        Assert.True(width >= 32);
    }

    /// <summary>Every design source embeds the vendor's wordmark with exactly the bytes of the file.</summary>
    [Fact]
    public void DesignSources_TheLogo_IsTheVendorFileUnchanged()
    {
        foreach (var name in DesignSources)
        {
            var text = File.ReadAllText(Path.Combine(RepositoryRoot(), "design", name));
            var images = EmbeddedPng().Matches(text);

            var image = Assert.Single(images);
            Assert.Equal(LogoDigest, Digest(Convert.FromBase64String(image.Groups[1].Value)));
        }
    }

    /// <summary>Every design source has its rendered WebP in the screenshots folder, the folder that ships.</summary>
    [Fact]
    public void Screenshots_EveryDesignSource_HasItsWebpImage()
    {
        foreach (var name in DesignSources)
        {
            var image = Path.Combine(
                RepositoryRoot(), "screenshots", Path.GetFileNameWithoutExtension(name) + ".webp");
            Assert.True(File.Exists(image), image + " is missing");
            Assert.Equal("RIFF", Encoding.ASCII.GetString(File.ReadAllBytes(image), 0, 4));
        }
    }

    /// <summary>The readme names where the logo and the icon came from.</summary>
    [Fact]
    public void Readme_TheBrandSection_NamesTheSourcesOfTheLogo()
    {
        var readme = File.ReadAllText(Path.Combine(RepositoryRoot(), "README.md"));

        Assert.Contains("https://www.aapanel.com/forum/assets/logo-kr3kouky.png", readme, StringComparison.Ordinal);
        Assert.Contains("https://www.aapanel.com/favicon.ico", readme, StringComparison.Ordinal);
    }
}
