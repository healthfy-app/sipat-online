namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>One round over the orders of the last <paramref name="Window"/>, up to <paramref name="Take"/> of them.</summary>
public sealed record SettleWaitingOrdersCommand(TimeSpan Window, int Take);
