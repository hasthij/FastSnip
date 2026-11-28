using System.Diagnostics;
using System.IO.Compression;
using System.Net.Http;
using System.Text.Json;

namespace FastSnip.App.Services;

/// Checks GitHub Releases for a newer FastSnip and installs it with the zip's own install script.
public static class Updater
{
    private const string Repo = "hasthij/FastSnip";
    private static readonly HttpClient Http = Make();

    public sealed record Release(Version Version, string Tag, string PageUrl, string? ZipUrl);

    private static HttpClient Make()
    {
        var c = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        c.DefaultRequestHeaders.UserAgent.ParseAdd("FastSnip-updater");
        return c;
    }

    public static Version Current()
    {
        var parts = Pages.AboutPage.AppVersion().Split(' ')[0].Split('.');
        return Version.TryParse(string.Join('.', parts), out var v) ? v : new Version(0, 0, 0);
    }

    /// The newest release if it is newer than this build; null when up to date. Throws on network errors.
    public static async Task<Release?> CheckAsync()
    {
        using var doc = JsonDocument.Parse(await Http.GetStringAsync($"https://api.github.com/repos/{Repo}/releases/latest"));
        var root = doc.RootElement;
        var tag = root.GetProperty("tag_name").GetString() ?? "";
        if (!Version.TryParse(tag.TrimStart('v'), out var latest)) return null;
        if (latest <= Current()) return null;

        string? zip = null;
        foreach (var a in root.GetProperty("assets").EnumerateArray())
        {
            var name = a.GetProperty("name").GetString() ?? "";
            if (name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                zip = a.GetProperty("browser_download_url").GetString();
        }
        return new Release(latest, tag, root.GetProperty("html_url").GetString() ?? "", zip);
    }

    /// Downloads the release zip and starts its installer, which closes FastSnip and reopens it updated.
    public static async Task InstallAsync(Release r)
    {
        if (r.ZipUrl == null) throw new InvalidOperationException("This release has no download.");
        var dir = Path.Combine(Path.GetTempPath(), "FastSnip-update", r.Tag);
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
        Directory.CreateDirectory(dir);
        var zip = Path.Combine(dir, "update.zip");
        await using (var s = await Http.GetStreamAsync(r.ZipUrl))
        await using (var f = File.Create(zip))
            await s.CopyToAsync(f);
        ZipFile.ExtractToDirectory(zip, dir);
        Process.Start(new ProcessStartInfo("powershell.exe",
            $"-NoProfile -ExecutionPolicy Bypass -File \"{Path.Combine(dir, "install.ps1")}\"")
        { UseShellExecute = true, WorkingDirectory = dir });
    }
}
