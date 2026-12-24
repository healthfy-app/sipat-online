using SipatOnline.Learning.Domain.Ranking;

namespace SipatOnline.Learning.Application.Ranking;

/// <summary>What an open ranking says first: what it shows, and the choices this person has.</summary>
public sealed record RankingHead(bool ShowGroups, string? Prize, string By, string Scope, string Period, string? MyUnit, string? MySector,
    bool CanScopeUnit, bool CanScopeSector, bool HasUnits, bool HasSectors)
{
    public static RankingHead Of(RankingView view, RankingSettings settings, RankingBoard board)
    {
        var (unit, sector, several) = (view.Me?.UnitId, view.Me?.SectorId, board.Units.Count > 1);
        return new RankingHead(settings.ShowGroups, settings.Prize, view.By, view.Scope, view.Period, board.UnitName(unit), board.SectorName(sector),
            // nobody without a unit can ask for "my unit"
            CanScopeUnit: unit is not null && several, CanScopeSector: sector is not null, HasUnits: several, HasSectors: board.Sectors.Count > 0);
    }
}
