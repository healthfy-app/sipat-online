namespace SipatOnline.Tenancy.Application.Orders.Charging;

/// <summary>One round over the charges that ended in the last <paramref name="Window"/>, or have not ended yet, up to <paramref name="Take"/>.</summary>
public sealed record SettleWaitingOrdersCommand(TimeSpan Window, int Take);
