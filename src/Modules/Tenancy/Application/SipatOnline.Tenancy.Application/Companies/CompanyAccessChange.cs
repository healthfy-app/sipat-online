namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>A record of a change of the last open day, as the audit keeps it: "old→new" and where it came from.</summary>
public sealed record CompanyAccessChange(DateTimeOffset At, string Detail);
