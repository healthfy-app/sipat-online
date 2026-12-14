namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>A page of a list of Asaas.</summary>
internal sealed record AsaasPage<T>(IReadOnlyList<T>? Data, bool HasMore);
