namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>An address the notices of an account go to, as Asaas lists it.</summary>
internal sealed record AsaasWebhook(string? Id, string? Url, bool Enabled, bool Interrupted);
