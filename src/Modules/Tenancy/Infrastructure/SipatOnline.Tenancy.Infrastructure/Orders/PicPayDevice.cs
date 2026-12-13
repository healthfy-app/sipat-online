namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>Where the buyer's request came from, which PicPay's fraud check asks for. It is sent and not kept.</summary>
internal sealed record PicPayDevice(string Ip);
