using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Users;

/// <summary><c>Standings</c>: of each account of the page, when it was asked for with them.</summary>
public sealed record UserAccountPage(
    IReadOnlyList<User> Items,
    int Offset,
    int Limit,
    int TotalCount,
    IReadOnlyDictionary<Guid, AccountStanding>? Standings = null);
