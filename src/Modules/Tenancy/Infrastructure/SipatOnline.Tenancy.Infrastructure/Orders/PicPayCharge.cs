namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>A charge as PicPay answers it, in the fields the site reads; the amounts are in cents.</summary>
internal sealed record PicPayCharge(string? ChargeStatus, int? Amount, int? OriginalAmount, int? RefundedAmount, IReadOnlyList<PicPayTransaction>? Transactions);
