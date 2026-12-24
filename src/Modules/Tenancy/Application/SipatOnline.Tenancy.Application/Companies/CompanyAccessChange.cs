namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>
/// A change of the last open day as the page of the company shows it: when, from which day to which (null: no term), and
/// where it came from in words. In fields, so the screen never takes a sentence apart.
/// </summary>
public sealed record CompanyAccessChange(DateTimeOffset At, DateOnly? Before, DateOnly? After, string Origin);
