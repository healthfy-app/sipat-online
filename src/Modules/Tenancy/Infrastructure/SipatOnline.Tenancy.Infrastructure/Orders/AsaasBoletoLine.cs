namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>The line of digits that pays a boleto, as Asaas answers it.</summary>
internal sealed record AsaasBoletoLine(string? IdentificationField);
