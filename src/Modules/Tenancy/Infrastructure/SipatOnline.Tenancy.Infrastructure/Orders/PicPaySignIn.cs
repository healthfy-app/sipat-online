using System.Text.Json.Serialization;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>What opens the API of PicPay for five minutes; the names are its own.</summary>
internal sealed record PicPaySignIn(
    [property: JsonPropertyName("client_id")] string ClientId,
    [property: JsonPropertyName("client_secret")] string ClientSecret,
    [property: JsonPropertyName("grant_type")] string GrantType = "client_credentials");
