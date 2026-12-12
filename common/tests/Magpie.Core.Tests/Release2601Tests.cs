using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Magpie.Core.Updates;
using Xunit;

namespace Magpie.Core.Tests;

/// <summary>
/// 26.0.1 (#183): the repository became "Magpie-Email-Client" (it was "Magpie-email-client"). GitHub writes its
/// download links with today's spelling, the check compared them letter for letter with the built-in name, so the
/// Update window refused every version and "Choose a version" stayed switched off. The owner / repository part is
/// now read the way GitHub reads it; everything else in the link stays exact.
/// </summary>
public class Release2601Tests
{
    private const string Tag = "v26.0.0";
    private const string Manifest = ReleaseCompatibility.AssetName;

    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    private static string Link(string repo, string file, string tag = Tag) => $"https://github.com/{repo}/releases/download/{tag}/{file}";

    /// <summary>The built-in name in another letter case, so the tests keep their point if the constant is respelled.</summary>
    private static string Upper => UpdateClient.Repo.ToUpperInvariant();
    private static string Lower => UpdateClient.Repo.ToLowerInvariant();

    [Fact]
    public void The_built_in_name_is_the_one_these_tests_are_about() =>
        Assert.Equal("krishnabhunia/magpie-email-client", Lower);

    [Theory]
    [InlineData("krishnabhunia/Magpie-email-client")]     // the name when the check was written
    [InlineData("krishnabhunia/Magpie-Email-Client")]     // the name GitHub writes since December 2026
    [InlineData("krishnabhunia/magpie-email-client")]
    [InlineData("KrishnaBhunia/MAGPIE-EMAIL-CLIENT")]
    public void The_repository_name_is_read_without_regard_to_letter_case(string repo)
    {
        Assert.True(UpdateClient.IsReleaseAssetUrl(Link(repo, Manifest), Tag, Manifest));
        Assert.True(UpdateClient.IsReleaseAssetUrl(Link(repo, Manifest + ".sha256"), Tag, Manifest + ".sha256"));
        Assert.True(UpdateClient.IsReleaseAssetUrl(Link(repo, "Magpie.exe"), Tag, "Magpie.exe"));
        Assert.True(UpdateClient.IsReleaseAssetUrl(Link(repo, "Magpie.exe", "v26.0.1-beta001"), "v26.0.1-beta001", "Magpie.exe"));
    }

    [Theory]
    [InlineData("https://github.com/someone-else/Magpie-Email-Client/releases/download/v26.0.0/Magpie.update.json")]      // another owner
    [InlineData("https://github.com/krishnabhunia/Magpie-Email-Client-2/releases/download/v26.0.0/Magpie.update.json")]   // another repository
    [InlineData("https://github.com/krishnabhunia/Magpie-Email/releases/download/v26.0.0/Magpie.update.json")]
    [InlineData("https://github.com/krishnabhunia/evict-uninstaller/releases/download/v26.0.0/Magpie.update.json")]
    [InlineData("https://github.com/krishnabhunia/Magpıe-Email-Client/releases/download/v26.0.0/Magpie.update.json")] // dotless i: a look-alike, not the name
    [InlineData("https://github.com/Krishnabhunia/Magpie-Email-Client/releases/download/v26.0.0/Magpie.update.json")] // Kelvin sign for K
    [InlineData("https://example.org/krishnabhunia/Magpie-Email-Client/releases/download/v26.0.0/Magpie.update.json")]    // another site
    [InlineData("https://github.com.example.org/krishnabhunia/Magpie-Email-Client/releases/download/v26.0.0/Magpie.update.json")]
    [InlineData("https://raw.githubusercontent.com/krishnabhunia/Magpie-Email-Client/releases/download/v26.0.0/Magpie.update.json")]
    [InlineData("http://github.com/krishnabhunia/Magpie-Email-Client/releases/download/v26.0.0/Magpie.update.json")]      // not https
    [InlineData("https://github.com:444/krishnabhunia/Magpie-Email-Client/releases/download/v26.0.0/Magpie.update.json")]
    [InlineData("https://someone@github.com/krishnabhunia/Magpie-Email-Client/releases/download/v26.0.0/Magpie.update.json")]
    [InlineData("https://github.com/krishnabhunia/Magpie-Email-Client/releases/download/v26.0.0/Magpie.update.json?x=1")]
    [InlineData("https://github.com/krishnabhunia/Magpie-Email-Client/releases/download/v26.0.0/Magpie.update.json#x")]
    [InlineData("https://github.com/krishnabhunia/Magpie-Email-Client/releases/download/v25.0.0/Magpie.update.json")]     // another release
    [InlineData("https://github.com/krishnabhunia/Magpie-Email-Client/releases/download/V26.0.0/Magpie.update.json")]     // the tag stays exact
    [InlineData("https://github.com/krishnabhunia/Magpie-Email-Client/releases/download/v26.0.0/magpie.update.json")]     // the file name stays exact
    [InlineData("https://github.com/krishnabhunia/Magpie-Email-Client/releases/download/v26.0.0/Magpie.exe")]             // another file
    [InlineData("https://github.com/krishnabhunia/Magpie-Email-Client/Releases/Download/v26.0.0/Magpie.update.json")]     // only the name folds
    [InlineData("https://github.com/krishnabhunia/Magpie-Email-Client/releases/download/v26.0.0/extra/Magpie.update.json")]
    [InlineData("https://github.com/krishnabhunia/Magpie-Email-Client/../evict-uninstaller/releases/download/v26.0.0/Magpie.update.json")]
    [InlineData("https://github.com/krishnabhunia/Magpie-Email-Client")]
    [InlineData("https://github.com/krishnabhunia/Magpie-Email-Client/")]
    [InlineData("krishnabhunia/Magpie-Email-Client/releases/download/v26.0.0/Magpie.update.json")]
    [InlineData("")]
    [InlineData(null)]
    public void Any_other_place_is_still_refused(string? url) =>
        Assert.False(UpdateClient.IsReleaseAssetUrl(url, Tag, Manifest));

    /// <summary>The releases list as GitHub answers it today: asked for by the built-in name, links in the new spelling.</summary>
    private static string ReleasesJson(string repo, string tag, bool prerelease, params string[] files) =>
        JsonSerializer.Serialize(new[]
        {
            new
            {
                tag_name = tag, draft = false, prerelease, body = "notes",
                html_url = $"https://github.com/{repo}/releases/tag/{tag}",
                published_at = "2026-12-12T07:15:49Z",
                assets = files.Select(f => new { name = f, size = 3L, browser_download_url = Link(repo, f, tag) }).ToArray(),
            },
        });

    private static readonly string[] Files = ["Magpie.exe", "Magpie.exe.sha256", Manifest, Manifest + ".sha256"];

    /// <summary>The compatibility file of the real v26.0.0 release, with the program's checksum of the test's own bytes.</summary>
    private static byte[] ManifestBytes(string version, byte[] program) => Encoding.UTF8.GetBytes($$"""
        {
          "formatVersion": 1,
          "version": "{{version}}",
          "databaseSchemaMin": 11,
          "databaseSchemaMax": 11,
          "settingsSchemaMin": 1,
          "settingsSchemaMax": 1,
          "installKinds": [
            "windows-portable",
            "windows-per-user"
          ],
          "assetSha256": {
            "Magpie.exe": "{{Hash(program)}}"
          }
        }
        """);

    private static (UpdateClient Client, Http Http, ReleaseInfo Release, bool Prerelease) Published(string repo, string tag = Tag, bool prerelease = false)
    {
        var (info, pre) = Assert.Single(UpdateClient.ParseReleases(ReleasesJson(repo, tag, prerelease, Files), UpdateAsset.WindowsExe, includeUnavailable: true));
        byte[] program = [1, 2, 3];
        var manifest = ManifestBytes(info.Version.ToString(), program);
        var http = new Http();
        http.Files[info.ExeUrl] = program;
        http.Files[info.ShaUrl] = Encoding.ASCII.GetBytes(Hash(program) + "  Magpie.exe\n");
        http.Files[info.ManifestUrl] = manifest;
        http.Files[info.ManifestShaUrl] = Encoding.ASCII.GetBytes(Hash(manifest) + "\n");
        return (new UpdateClient(new HttpClient(http)), http, info, pre);
    }

    [Theory]
    [InlineData("krishnabhunia/Magpie-Email-Client", "v26.0.0", false, "Update to v26.0.0")]
    [InlineData("krishnabhunia/Magpie-Email-Client", "v26.0.1-beta001", true, "Update to v26.0.1-beta001")]
    [InlineData("krishnabhunia/Magpie-email-client", "v26.0.0", false, "Update to v26.0.0")]
    [InlineData("KRISHNABHUNIA/MAGPIE-EMAIL-CLIENT", "v26.0.0", false, "Update to v26.0.0")]
    public async Task A_release_can_be_chosen_whatever_the_letter_case_of_the_repository_name(string repo, string tag, bool beta, string button)
    {
        var (client, _, release, prerelease) = Published(repo, tag, beta);
        Assert.Contains(repo, release.ManifestUrl);

        var manifest = await client.LoadCompatibilityAsync(release, default);

        Assert.NotNull(manifest);
        // What the Update window does with it (VersionHistoryWindow.LoadAsync), for a copy put in by the installer.
        var choice = new VersionChoice(release, prerelease,
            UpdateCompatibility.Evaluate(release, manifest, new UpdateProfile(11, 1), UpdateInstallKinds.WindowsPerUser));
        Assert.True(choice.Compatibility.CanInstall, choice.Compatibility.Reason);
        Assert.True(VersionWindows.Installable(choice));
        Assert.Equal("", VersionWindows.Note(choice));
        Assert.Equal(button, VersionWindows.Action(choice, older: false));
        Assert.Equal(beta
                ? "A beta asks one question before it installs. The download is checked against its SHA-256 first."
                : "A release installs without a question. The download is checked against its SHA-256 before it is installed.",
            VersionWindows.Status(choice, older: false, [choice], []));
    }

    [Fact]
    public async Task The_chosen_version_downloads_and_is_checked_whatever_the_letter_case()
    {
        using var dir = new TempDir();
        var (client, http, release, _) = Published("krishnabhunia/Magpie-Email-Client");
        var manifest = await client.LoadCompatibilityAsync(release, default);

        var (path, sha) = await client.DownloadCheckedAsync(release, dir.Path, null, default, manifest);

        Assert.Equal(Hash([1, 2, 3]), sha);
        Assert.Equal(new byte[] { 1, 2, 3 }, File.ReadAllBytes(path));
        Assert.Contains(release.ExeUrl, http.Requests);
    }

    [Theory]
    [InlineData("someone-else/Magpie-Email-Client")]
    [InlineData("krishnabhunia/Magpie-Email-Client-2")]
    public async Task A_release_of_another_repository_is_refused_before_anything_is_fetched(string repo)
    {
        using var dir = new TempDir();
        var (client, http, release, _) = Published(repo);

        var error = await Assert.ThrowsAsync<InvalidDataException>(() => client.LoadCompatibilityAsync(release, default));
        Assert.Equal("The release file is not published at the expected Magpie GitHub location.", error.Message);
        Assert.Empty(http.Requests);

        // The download refuses it too, even with compatibility information that is right in every other way.
        var own = Published(UpdateClient.Repo);
        var manifest = await own.Client.LoadCompatibilityAsync(own.Release, default);
        await Assert.ThrowsAsync<InvalidDataException>(() => client.DownloadCheckedAsync(release, dir.Path, null, default, manifest));
        Assert.DoesNotContain(release.ExeUrl, http.Requests);
        Assert.Empty(Directory.GetFiles(dir.Path));
    }

    [Fact]
    public async Task A_program_link_in_another_repository_is_refused_even_when_the_compatibility_file_is_ours()
    {
        using var dir = new TempDir();
        var (client, http, release, _) = Published("krishnabhunia/Magpie-Email-Client");
        var manifest = await client.LoadCompatibilityAsync(release, default);
        var elsewhere = new ReleaseInfo
        {
            Version = release.Version, Tag = release.Tag, AssetName = release.AssetName,
            ExeUrl = Link("someone-else/Magpie-Email-Client", "Magpie.exe"), ShaUrl = release.ShaUrl,
            ManifestUrl = release.ManifestUrl, ManifestShaUrl = release.ManifestShaUrl,
        };
        http.Files[elsewhere.ExeUrl] = [1, 2, 3];

        await Assert.ThrowsAsync<InvalidDataException>(() => client.DownloadCheckedAsync(elsewhere, dir.Path, null, default, manifest));

        Assert.DoesNotContain(elsewhere.ExeUrl, http.Requests);
        Assert.Empty(Directory.GetFiles(dir.Path));
    }

    [Fact]
    public void Both_spellings_of_the_built_in_name_differ_from_it_only_in_letter_case()
    {
        Assert.NotEqual(Upper, Lower);
        Assert.True(UpdateClient.IsReleaseAssetUrl(Link(Upper, Manifest), Tag, Manifest));
        Assert.True(UpdateClient.IsReleaseAssetUrl(Link(Lower, Manifest), Tag, Manifest));
    }

    private sealed class Http : HttpMessageHandler
    {
        public Dictionary<string, byte[]> Files { get; } = new(StringComparer.Ordinal);
        public List<string> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var url = request.RequestUri!.ToString();
            Requests.Add(url);
            return Task.FromResult(Files.TryGetValue(url, out var bytes)
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(bytes) }
                : new HttpResponseMessage(HttpStatusCode.NotFound));
        }
    }
}
