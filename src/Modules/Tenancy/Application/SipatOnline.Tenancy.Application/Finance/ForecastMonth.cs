using SipatOnline.Tenancy.Domain.Finance;

namespace SipatOnline.Tenancy.Application.Finance;

/// <summary>A month ahead: what is already sold and due in it, and the renewals expected in it.</summary>
public sealed record ForecastMonth(int Year, int Month, decimal ToReceive, RenewalAmount Renewal);
