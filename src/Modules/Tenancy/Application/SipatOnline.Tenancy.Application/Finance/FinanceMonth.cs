using SipatOnline.Tenancy.Domain.Finance;

namespace SipatOnline.Tenancy.Application.Finance;

/// <summary>A month of the year: its sales, what came in, what is due in it and the renewals expected in it.</summary>
public sealed record FinanceMonth(int Month, int Sales, int People, decimal Received, decimal ToReceive, RenewalAmount Renewal);
