namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>The registration of the address the notices go to, with the token each of them brings.</summary>
internal sealed record AsaasNewWebhook(string Name, string Url, string Email, bool Enabled, bool Interrupted, int ApiVersion, string AuthToken,
    string SendType, IReadOnlyList<string> Events);
