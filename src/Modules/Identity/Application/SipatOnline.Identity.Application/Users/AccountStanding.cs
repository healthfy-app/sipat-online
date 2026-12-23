using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Identity.Application.Users;

/// <summary>What an account is in its company: its level, and the unit it is of.</summary>
public sealed record AccountStanding(CompanyLevel Level, Guid? UnitId);
