using System.Net;
using Transporter;

int checks = 0;
void Assert(bool condition, string description)
{
    if (!condition) throw new Exception(description);
    checks++;
}

const string valid = """{"tag_name":"v0.6.0","draft":false,"prerelease":false,"html_url":"https://untrusted.invalid/evil.exe"}""";
using (var client = new HttpClient(new FakeHandler(HttpStatusCode.OK, valid)))
{
    var release = await UpdateService.FetchLatestAsync(client, CancellationToken.None);
    Assert(release?.Version == new Version(0, 6, 0), "Stable release version must parse");
    Assert(UpdateService.IsNewer(release!.Version, new Version(0, 5, 0, 0)), "New release should be offered");
    Assert(!UpdateService.IsNewer(new Version(0, 5, 0), new Version(0, 5, 0, 0)), "Equal versions must not offer a reinstall");
    Assert(!UpdateService.IsNewer(new Version(0, 4, 0), new Version(0, 5, 0, 0)), "Older release must not offer a downgrade");
    Assert(UpdateService.ReleasePage == "https://github.com/feraszen/Transporter/releases/latest", "Download page must not come from metadata");
}
using (var client = new HttpClient(new FakeHandler(HttpStatusCode.NotFound, "{}")))
    Assert(await UpdateService.FetchLatestAsync(client, CancellationToken.None) is null, "Empty release history should be handled");

foreach (var status in new[] { HttpStatusCode.Forbidden, HttpStatusCode.MovedPermanently, HttpStatusCode.InternalServerError })
{
    using var client = new HttpClient(new FakeHandler(status, valid));
    bool rejected = false;
    try { await UpdateService.FetchLatestAsync(client, CancellationToken.None); }
    catch (HttpRequestException) { rejected = true; }
    Assert(rejected, "Rate limits, redirects and server errors must not become update offers");
}
foreach (string invalid in new[]
{
    """{"tag_name":"v0.6.0","draft":true,"prerelease":false}""",
    """{"tag_name":"v0.6.0","draft":false,"prerelease":true}""",
    """{"tag_name":"../../evil.exe","draft":false,"prerelease":false}""",
    """{"tag_name":"v0.6.0-beta","draft":false,"prerelease":false}""",
    """{"tag_name":"v0.6.0"}"""
})
{
    bool rejected = false;
    try { UpdateService.ParseRelease(invalid); }
    catch (InvalidDataException) { rejected = true; }
    Assert(rejected, "Unpublished, prerelease or malformed versions must not be offered");
}
Console.WriteLine($"PASS: {checks} update checks; all HTTP responses were simulated, no network request made.");

internal sealed class FakeHandler(HttpStatusCode status, string json) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.RequestUri?.AbsoluteUri != "https://api.github.com/repos/feraszen/Transporter/releases/latest")
            throw new Exception("Update request escaped the intended GitHub repository");
        return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(json) });
    }
}
