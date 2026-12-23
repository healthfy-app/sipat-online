namespace SipatOnline.Learning.Application.Ranking;

/// <summary>One participant of the company with what they made in the games that count; <paramref name="Games"/> 0: has not played.</summary>
public sealed record RankingPlayer(Guid Id, string Name, Guid? UnitId, Guid? SectorId, int Points, int Stars, int Games, DateTimeOffset? Reached)
{
    public string FirstName => Name.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? Name;
}
