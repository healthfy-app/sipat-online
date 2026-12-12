namespace SipatOnline.Identity.Application.Team;

/// <summary>One level that was given or taken: when, by whom, whose, and of which unit. <c>What</c>: admin.given, admin.removed, unit.given, unit.removed.</summary>
public sealed record TeamEvent(DateTimeOffset At, string What, string By, string Whose, string? Unit);
