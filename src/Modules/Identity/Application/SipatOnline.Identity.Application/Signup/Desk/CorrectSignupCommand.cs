namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>What someone of the company puts right in a request before letting it in.</summary>
public sealed record CorrectSignupCommand(Guid Id, string? Name, string? Registration, Guid? UnitId, Guid? SectorId);
