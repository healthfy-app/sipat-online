namespace SipatOnline.Tenancy.Application.Finance;

/// <param name="Year">The year to show; none, or one out of reach, is the year we are in.</param>
public sealed record GetFinanceReportQuery(int? Year);
