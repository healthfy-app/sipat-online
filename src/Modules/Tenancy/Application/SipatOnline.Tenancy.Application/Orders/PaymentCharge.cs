namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>A charge made by the gateway: its id there, its page, the boleto's file and, for Pix, the code to copy.</summary>
public sealed record PaymentCharge(string Id, string? PageUrl, string? BoletoUrl, string? PixCode);
