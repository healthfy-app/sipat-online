namespace SipatOnline.Tenancy.Application.Orders.Buyers;

/// <summary>The checkout asks whether the CNPJ typed in it bought before.</summary>
public sealed record KnownCompanyQuery(string? Cnpj);
