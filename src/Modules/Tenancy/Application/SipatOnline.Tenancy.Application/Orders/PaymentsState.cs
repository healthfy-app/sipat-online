using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// Whether there is an account to charge with (without one the site sells by quote and by WhatsApp), whether it is of the
/// gateway's test environment, where no money moves, and the terms of the card when the site takes one typed on it.
/// </summary>
public sealed record PaymentsState(bool On, bool Test, CardTerms? Card = null);
