namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// Whether there is an account to charge with (without one the site sells by quote and by WhatsApp), and whether it is of the
/// gateway's test environment, where no money moves.
/// </summary>
public sealed record PaymentsState(bool On, bool Test);
