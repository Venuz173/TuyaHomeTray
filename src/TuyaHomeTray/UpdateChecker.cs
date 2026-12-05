using System.Net.Http.Headers;
using System.Reflection;
using System.Text.Json;

namespace TuyaHomeTray;

/// <summary>Checks the latest release on GitHub and compares it with this version.</summary>
internal static class UpdateChecker
{
    public const string Repository = "Venuz173/TuyaHomeTray";
    public static string RepositoryUrl => $"https://github.com/{Repository}";
    public static string ReleasesUrl => $"{RepositoryUrl}/releases";

    public static Version CurrentVersion =>
        Assembly.GetExecutingAssembly().GetName().Version is { } v ? new Version(v.Major, v.Minor, Math.Max(v.Build, 0)) : new Version(0, 0, 0);

    public sealed record Result(bool UpdateAvailable, Version? LatestVersion, string PageUrl, string Message);

    public static async Task<Result> CheckAsync(CancellationToken ct = default)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("TuyaHomeTray", CurrentVersion.ToString()));
        http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));

        using var response = await http.GetAsync($"https://api.github.com/repos/{Repository}/releases/latest", ct);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            return new Result(false, null, ReleasesUrl, "No releases have been published yet. You have the latest version.");

        response.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        var root = doc.RootElement;

        string tag = root.TryGetProperty("tag_name", out var t) ? t.GetString() ?? "" : "";
        string page = root.TryGetProperty("html_url", out var u) ? u.GetString() ?? ReleasesUrl : ReleasesUrl;

        if (!TryParseVersion(tag, out var latest))
            return new Result(false, null, page, $"Could not read the latest version (\"{tag}\").");

        return latest > CurrentVersion
            ? new Result(true, latest, page, $"Version {latest} is available (you have {CurrentVersion}).")
            : new Result(false, latest, page, $"You have the latest version ({CurrentVersion}).");
    }

    /// <summary>Accepts tags like "v0.3.0", "0.3", "v1.2.3-beta".</summary>
    public static bool TryParseVersion(string tag, out Version version)
    {
        var text = tag.Trim().TrimStart('v', 'V');
        int dash = text.IndexOfAny(new[] { '-', '+' });
        if (dash >= 0) text = text[..dash];
        if (Version.TryParse(text, out var v))
        {
            version = new Version(v.Major, v.Minor, Math.Max(v.Build, 0));
            return true;
        }
        version = new Version(0, 0, 0);
        return false;
    }
}
