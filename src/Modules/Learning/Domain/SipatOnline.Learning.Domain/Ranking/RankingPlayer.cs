namespace SipatOnline.Learning.Domain.Ranking;

/// <summary>One participant of the company with what they made in the games that count.</summary>
public sealed record RankingPlayer(Guid Id, string Name, Guid? UnitId, Guid? SectorId, int Points, int Stars, int Games, DateTimeOffset? Reached)
{
    /// <summary>Finished a game. Who got it all wrong, and has no point to be placed by, has played too.</summary>
    public bool HasPlayed => Games > 0;

    /// <summary>Made a point, and so has a place.</summary>
    public bool HasPlace => Points > 0;

    public string FirstName => Name.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? Name;
}
