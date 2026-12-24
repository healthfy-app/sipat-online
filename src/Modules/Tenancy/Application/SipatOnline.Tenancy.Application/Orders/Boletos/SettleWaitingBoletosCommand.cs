namespace SipatOnline.Tenancy.Application.Orders.Boletos;

/// <summary>One round over the boletos that ended in the last <paramref name="Window"/>, or have not ended yet, up to <paramref name="Take"/>.</summary>
public sealed record SettleWaitingBoletosCommand(TimeSpan Window, int Take);
