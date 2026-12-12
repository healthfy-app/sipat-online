namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>Why PicPay refused, without what was sent to it.</summary>
internal sealed record PicPayRefusal(string? Message, string? BusinessCode);
