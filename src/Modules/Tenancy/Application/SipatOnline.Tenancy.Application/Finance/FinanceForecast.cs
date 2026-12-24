using SipatOnline.Tenancy.Domain.Finance;

namespace SipatOnline.Tenancy.Application.Finance;

/// <summary>The month we are in and the twelve after it, and the renewals expected in them, the nearest first.</summary>
public sealed record FinanceForecast(IReadOnlyList<ForecastMonth> Months, IReadOnlyList<ExpectedRenewal> Renewals);
