namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>A change of the last open day as the page of the company shows it: when, and "old→new" with where it came from.</summary>
public sealed record CompanyAccessChange(DateTimeOffset At, string Detail);
