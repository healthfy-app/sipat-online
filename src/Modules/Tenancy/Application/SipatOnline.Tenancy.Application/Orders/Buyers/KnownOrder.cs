namespace SipatOnline.Tenancy.Application.Orders.Buyers;

/// <summary>A paid order of a customer, and the company it has.</summary>
public sealed record KnownOrder(Guid OrderId, string Cnpj, DateTimeOffset CreatedAt, KnownCompany Company);
