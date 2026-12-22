using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Transporter;

internal sealed record ReleaseInfo(string Tag, Version Version);

internal static class UpdateService
{
    internal const string ApiUrl = "https://api.github.com/repos/feraszen/Transporter/releases/latest";
    internal const string ReleasePage = "https://github.com/feraszen/Transporter/releases/latest";

    public static HttpClient CreateClient()
    {
        var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
        {
            Timeout = TimeSpan.FromSeconds(15),
            MaxResponseContentBufferSize = 1024 * 1024
        };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Transporter/" + typeof(UpdateService).Assembly.GetName().Version);
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        client.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");
        return client;
    }

    public static async Task<ReleaseInfo?> FetchLatestAsync(HttpClient client, CancellationToken cancellationToken)
    {
        // This is the only update endpoint. No credentials, device details or filenames are sent.
        using var response = await client.GetAsync(ApiUrl, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        string json = await response.Content.ReadAsStringAsync(cancellationToken);
        return ParseRelease(json);
    }

    internal static ReleaseInfo ParseRelease(string json)
    {
        using var document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 16 });
        JsonElement root = document.RootElement;
        if (!root.TryGetProperty("draft", out var draft) || draft.ValueKind != JsonValueKind.False
            || !root.TryGetProperty("prerelease", out var prerelease) || prerelease.ValueKind != JsonValueKind.False
            || !root.TryGetProperty("tag_name", out var tag) || tag.ValueKind != JsonValueKind.String)
            throw new InvalidDataException("GitHub did not return a stable published release.");
        string value = tag.GetString()!;
        if (value.Length > 64 || !Regex.IsMatch(value, @"^v?(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$", RegexOptions.CultureInvariant)
            || !Version.TryParse(value.TrimStart('v'), out var version))
            throw new InvalidDataException("The GitHub release has an unsupported version tag.");
        // URLs and asset commands in release metadata are never trusted or executed.
        return new ReleaseInfo(value, version);
    }

    internal static bool IsNewer(Version published, Version installed)
        => new Version(published.Major, published.Minor, Math.Max(0, published.Build))
            > new Version(installed.Major, installed.Minor, Math.Max(0, installed.Build));
}
