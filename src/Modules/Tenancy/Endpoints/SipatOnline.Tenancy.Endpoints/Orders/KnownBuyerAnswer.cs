namespace SipatOnline.Tenancy.Endpoints.Orders;

/// <summary>Whether the CNPJ bought before, and never which company it is.</summary>
internal sealed record KnownBuyerAnswer(bool Known);
