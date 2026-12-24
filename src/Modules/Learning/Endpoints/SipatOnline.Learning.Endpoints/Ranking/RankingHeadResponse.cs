using SipatOnline.Learning.Application.Ranking;

namespace SipatOnline.Learning.Endpoints.Ranking;

/// <summary>What every open ranking says first. The page tells it from a closed one by <paramref name="Visible"/>.</summary>
public sealed record RankingHeadResponse(bool Visible, bool ShowGroups, string? Prize, string By, string Scope, string Period,
    string? MyUnit, string? MySector, bool CanScopeUnit, bool CanScopeSector, bool HasUnits, bool HasSectors)
{
    public static RankingHeadResponse From(RankingHead head) => new(true, head.ShowGroups, head.Prize, head.By, head.Scope, head.Period,
        head.MyUnit, head.MySector, head.CanScopeUnit, head.CanScopeSector, head.HasUnits, head.HasSectors);
}
