using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Infrastructure.Persistence.Identity;

namespace SipatOnline.IntegrationTests.Learning.Participation;

/// <summary>
/// The API calls and the logo that the certificate tests share.
/// </summary>
public abstract class LearningEngagementScene
{
    protected static readonly byte[] Logo = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAIAAACQd1PeAAAADElEQVR4nGP4z8AAAAMBAQDJ/pLvAAAAAElFTkSuQmCC");

    protected static async Task CreateParticipant(UserManager<PlatformIdentityUser> users, Guid tenantId, string identifier)
    {
        var user = new PlatformIdentityUser
        {
            Id = Guid.NewGuid(),
            UserName = $"account-{Guid.NewGuid():N}",
            TenantId = tenantId,
            EmployeeIdentifier = identifier,
            NormalizedEmployeeIdentifier = identifier.ToUpperInvariant(),
            DisplayName = identifier,
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow
        };
        Assert.True((await users.CreateAsync(user, "ParticipantPassword123")).Succeeded);
        Assert.True((await users.AddToRoleAsync(user, PlatformRoles.Participant)).Succeeded);
    }

    protected static async Task<string> Token(HttpClient client)
    {
        var result = await client.GetFromJsonAsync<AntiforgeryTokenResponse>("/api/identity/antiforgery");
        Assert.NotNull(result?.RequestToken);
        return result.RequestToken;
    }

    protected static async Task<HttpResponseMessage> UploadLogo(HttpClient client, string path, byte[] bytes)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, path) { Content = new ByteArrayContent(bytes) };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        request.Headers.Add("X-CSRF-TOKEN", await Token(client));
        return await client.SendAsync(request);
    }
}
