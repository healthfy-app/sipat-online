using System.Net.Http.Json;
using SipatOnline.Identity.Endpoints.Sessions;

namespace SipatOnline.IntegrationTests.Support;

/// <summary>The token every write carries, asked as the page does.</summary>
internal static class Antiforgery
{
    /// <param name="host">The address of the portal, for a client that visits more than one; none is the client's own.</param>
    public static async Task<string> GetAntiforgeryTokenAsync(HttpClient client, string? host = null)
    {
        const string path = "/api/identity/antiforgery";
        using var response = await client.GetAsync(host is null ? path : $"https://{host}{path}");
        response.EnsureSuccessStatusCode();
        var token = await response.Content.ReadFromJsonAsync<AntiforgeryTokenResponse>();
        Assert.NotNull(token?.RequestToken);
        return token.RequestToken;
    }
}
