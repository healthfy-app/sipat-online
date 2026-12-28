namespace SipatOnline.Sipats.Application.Calendar;

/// <summary>A company of the calendar: its name, the colour and the logo it chose, and the last day it is open.</summary>
/// <param name="IsDemo">A company of the operation's own, to show or test the platform: not a client.</param>
/// <param name="AccessUntil">The last open day; null when the company has no term.</param>
public sealed record CalendarCompanyRow(Guid Id, string Name, string Color, string? LogoReference, bool IsDemo, DateOnly? AccessUntil);
