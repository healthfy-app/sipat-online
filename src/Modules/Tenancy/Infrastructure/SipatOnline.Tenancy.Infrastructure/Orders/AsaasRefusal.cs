namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>Why Asaas refused a request.</summary>
internal sealed record AsaasRefusal(IReadOnlyList<AsaasRefusalReason>? Errors);
