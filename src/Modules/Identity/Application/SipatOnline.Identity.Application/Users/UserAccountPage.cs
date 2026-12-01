using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Users;

/// <summary>What an account is in its company: its level, and the unit it is of.</summary>
public sealed record AccountStanding(CompanyLevel Level, Guid? UnitId);

/// <summary><c>Standings</c>: of each account of the page, when it was asked for with them.</summary>
public sealed record UserAccountPage(
    IReadOnlyList<User> Items,
    int Offset,
    int Limit,
    int TotalCount,
    IReadOnlyDictionary<Guid, AccountStanding>? Standings = null);
