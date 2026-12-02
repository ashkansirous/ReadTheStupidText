using System.Security.Cryptography;
using System.Text.Json;
using DinoReader.BookBuilder;
using Xunit;

namespace DinoReader.Tests;

// Slice 498: every copy of the app icon exists at the size tools/dino/icon/make-icons.mjs wrote it, and none is a picture of the old
// "Book hug" icon, so an old copy cannot creep back (a merge, a restore, a hand-copied file).
public class DinoIconFilesTests
{
    private const int PngHeaderLength = 26;
    private const int WidthOffset = 16;
    private const int HeightOffset = 20;
    private const int ColourTypeOffset = 25;

    private sealed record IconFile(string Path, int Width, int Height, bool Alpha);

    private static string IconFolder => Path.Combine(StarterBuilder.RepoRoot(), "tools", "dino", "icon");

    private static List<IconFile> Manifest()
    {
        using JsonDocument json = JsonDocument.Parse(File.ReadAllText(Path.Combine(IconFolder, "icon-files.json")));
        return json.RootElement.GetProperty("files").EnumerateArray()
            .Select(f => new IconFile(f.GetProperty("path").GetString()!, f.GetProperty("width").GetInt32(), f.GetProperty("height").GetInt32(), f.GetProperty("alpha").GetBoolean()))
            .ToList();
    }

    private static string FullPath(IconFile file) => Path.Combine(StarterBuilder.RepoRoot(), file.Path.Replace('/', Path.DirectorySeparatorChar));

    private static (int Width, int Height, bool Alpha) ReadPng(string path)
    {
        byte[] head = new byte[PngHeaderLength];
        using (FileStream stream = File.OpenRead(path))
        {
            Assert.Equal(PngHeaderLength, stream.Read(head, 0, PngHeaderLength));
        }

        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, head[..4]);
        int Big(int at) => (head[at] << 24) | (head[at + 1] << 16) | (head[at + 2] << 8) | head[at + 3];
        byte colourType = head[ColourTypeOffset];
        return (Big(WidthOffset), Big(HeightOffset), colourType is 4 or 6);
    }

    [Fact]
    public void TheManifest_NamesTheIconFilesOfEveryPlatform()
    {
        List<string> paths = Manifest().Select(f => f.Path).ToList();

        Assert.Contains(paths, p => p.EndsWith("mipmap-xxxhdpi/ic_launcher_foreground.png"));
        Assert.Contains(paths, p => p.EndsWith("mipmap-xxxhdpi/ic_launcher_monochrome.png"));
        Assert.Contains(paths, p => p.EndsWith("AppIcon-1024-light.png"));
        Assert.Contains(paths, p => p.EndsWith("Square150x150Logo.scale-200.png"));
        Assert.Contains(paths, p => p.EndsWith("Resources/Images/dino_icon.png"));
        Assert.Contains("site/dino/icon.png", paths);
        Assert.Equal(4, paths.Count(p => p.StartsWith("tools/dino/promo/") && p.EndsWith("assets/images/dino-icon.png")));
    }

    // The checked-in list tools/dino/icon/expected-sizes.txt (pinned from origin/main, not written by the script).
    private const int ExpectedFileCount = 75;
    private const string FeatureGraphic = "docs/store-listings/screenshots/dino/play-feature-graphic.png";

    private static List<IconFile> Expected() => File.ReadAllLines(Path.Combine(IconFolder, "expected-sizes.txt"))
        .Where(l => l.Length > 0 && l[0] != '#')
        .Select(l => l.Split(' '))
        .Select(p => new IconFile(p[0], int.Parse(p[1]), int.Parse(p[2]), bool.Parse(p[3])))
        .ToList();

    [Fact]
    public void TheExpectedList_HasExactlyTheIconFiles_AndTheManifestAgreesWithIt()
    {
        List<IconFile> expected = Expected();

        Assert.Equal(ExpectedFileCount, expected.Count);
        Assert.Equal(ExpectedFileCount, Manifest().Count);
        Assert.Equal(expected.OrderBy(f => f.Path, StringComparer.Ordinal), Manifest().OrderBy(f => f.Path, StringComparer.Ordinal));
    }

    [Fact]
    public void EveryIconFile_ExistsAtItsSizeWithItsAlpha()
    {
        Assert.All(Expected(), file =>
        {
            Assert.True(File.Exists(FullPath(file)), $"{file.Path} is missing: run node tools/dino/icon/make-icons.mjs");
            (int width, int height, bool alpha) = ReadPng(FullPath(file));
            Assert.True((file.Width, file.Height, file.Alpha) == (width, height, alpha), $"{file.Path} is {width}x{height} alpha={alpha}, expected {file.Width}x{file.Height} alpha={file.Alpha}");
        });
    }

    [Fact]
    public void ThePlayFeatureGraphic_Is1024By500()
    {
        (int width, int height, _) = ReadPng(Path.Combine(StarterBuilder.RepoRoot(), FeatureGraphic.Replace('/', Path.DirectorySeparatorChar)));

        Assert.Equal((1024, 500), (width, height));
    }

    [Fact]
    public void TheIosLightIcon_HasNoAlpha_AsAppleRequires()
    {
        IconFile light = Manifest().Single(f => f.Path.EndsWith("AppIcon-1024-light.png"));

        Assert.False(ReadPng(FullPath(light)).Alpha);
        Assert.Equal((1024, 1024), (light.Width, light.Height));
    }

    [Fact]
    public void NoIconFile_IsAnOldBookHugPicture()
    {
        HashSet<string> old = File.ReadAllLines(Path.Combine(IconFolder, "old-icon-hashes.txt"))
            .Where(l => l.Length > 0 && l[0] != '#')
            .Select(l => l.Split("  ")[0])
            .ToHashSet();

        Assert.True(old.Count > 50);
        List<IconFile> files = Expected();
        files.Add(new IconFile(FeatureGraphic, 0, 0, false));
        Assert.All(files, file =>
        {
            string hash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(FullPath(file)))).ToLowerInvariant();
            Assert.False(old.Contains(hash), $"{file.Path} is a picture of the old icon");
        });
    }

    [Fact]
    public void TheSourcePicture_IsTheNewIcon_AndNotTheOldPlayStoreOne()
    {
        string source = Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "Branding", "dino-icon-full.png");

        (int width, int height, bool alpha) = ReadPng(source);

        Assert.Equal((1254, 1254, false), (width, height, alpha));
    }
}
