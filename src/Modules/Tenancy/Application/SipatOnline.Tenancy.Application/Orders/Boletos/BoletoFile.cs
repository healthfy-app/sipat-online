namespace SipatOnline.Tenancy.Application.Orders.Boletos;

/// <summary>The boleto as a PDF, with the name it is saved under.</summary>
public sealed record BoletoFile(string Name, byte[] Content);
