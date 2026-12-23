using SipatOnline.Identity.Domain.Signup;

namespace SipatOnline.Identity.Application.Signup;

/// <summary>A request as its receipt finds it.</summary>
public sealed record SignupRequestFacts(SignupStatus Status, Guid? UserId, string Login, string Name, Guid? UnitId, Guid? SectorId);
