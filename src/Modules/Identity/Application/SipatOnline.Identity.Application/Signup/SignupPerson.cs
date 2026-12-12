namespace SipatOnline.Identity.Application.Signup;

/// <summary>Who the form says signs up, as the server understood it: the unit and the sector are of the company, the picture is clean.</summary>
public sealed record SignupPerson(string Name, string? Registration, string? Email, string? Phone, Guid? UnitId, Guid? SectorId, byte[]? Picture);
