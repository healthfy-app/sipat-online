namespace SipatOnline.Tenancy.Application.Orders.Buyers;

/// <summary>The company of a customer, as Pendentes names it: "CNPJ de cliente: {empresa}".</summary>
public sealed record KnownCompany(Guid Id, string Name);
