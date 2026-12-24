namespace SipatOnline.Learning.Application.Ranking;

/// <summary>
/// What someone gets of what they asked for. A choice they do not have becomes the whole company, by people: the dispute
/// between groups that the company hid, or the unit of who has none.
/// </summary>
/// <param name="Me">Who is looking; none for who does not play in the company.</param>
/// <param name="FirstNameOnly">The company shows only the first name of each one to the others.</param>
public sealed record RankingView(string By, string Scope, string Period, RankingPlayer? Me, bool FirstNameOnly)
{
    public static RankingView Of(RankingAsked asked, RankingSettings settings, string period, RankingPlayer? me)
    {
        var by = settings.ShowGroups && asked.By is RankingBy.Sector or RankingBy.Unit ? asked.By : RankingBy.People;
        var scope = by == RankingBy.Unit ? RankingScope.All
            : asked.Scope == RankingScope.Unit && me?.UnitId is not null ? RankingScope.Unit
            : asked.Scope == RankingScope.Sector && me?.SectorId is not null && by == RankingBy.People ? RankingScope.Sector
            : RankingScope.All;
        return new RankingView(by, scope, period, me, settings.FirstNameOnly);
    }

    /// <summary>Whether this person is in the part of the company it shows. "My sector" is the sector inside my unit: the people I work with.</summary>
    public bool Shows(RankingPlayer player) => Scope == RankingScope.All ||
        (player.UnitId == Me!.UnitId && (Scope == RankingScope.Unit || player.SectorId == Me.SectorId));

    public bool IsMe(RankingPlayer player) => player.Id == Me?.Id;

    /// <summary>The name this person is shown by: each one always sees their own whole.</summary>
    public string NameOf(RankingPlayer player) => FirstNameOnly && !IsMe(player) ? player.FirstName : player.Name;

    /// <summary>Whether their picture is shown: where the company shows only first names, a face would say the rest, so each one sees only their own.</summary>
    public bool ShowsFaceOf(RankingPlayer player) => !FirstNameOnly || IsMe(player);
}
