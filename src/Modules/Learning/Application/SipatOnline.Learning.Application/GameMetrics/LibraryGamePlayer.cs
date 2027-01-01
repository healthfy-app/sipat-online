namespace SipatOnline.Learning.Application.GameMetrics;

/// <summary>Somebody of any company who finished a game of the library, as <see cref="GamePlayer"/> is one of a company.</summary>
public sealed record LibraryGamePlayer(
    Guid PersonId, string? Person, string? Login, Guid CompanyId, string? Company, int Stars, int Points, DateTimeOffset PlayedAt);
