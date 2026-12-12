using System.Text.Json.Serialization;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>The answer to <see cref="PicPaySignIn"/>.</summary>
internal sealed record PicPayToken(
    [property: JsonPropertyName("access_token")] string? AccessToken,
    [property: JsonPropertyName("expires_in")] int ExpiresIn);
