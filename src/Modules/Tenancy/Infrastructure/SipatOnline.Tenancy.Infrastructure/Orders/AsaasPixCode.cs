namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>The Pix code of a charge, to copy or to draw as a QR Code, and until when it can be paid, in the hour of Brasília.</summary>
internal sealed record AsaasPixCode(string? Payload, string? ExpirationDate);
