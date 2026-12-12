namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>A charge made by the gateway: its id there, its page, the boleto's file, for Pix the code to copy, and until when it can be paid.</summary>
public sealed record PaymentCharge(string Id, string? PageUrl, string? BoletoUrl, string? PixCode, DateTimeOffset? Until = null);
