namespace SipatOnline.Learning.Application.Draws;

/// <summary>A round as the screen shows it: its prize and unit, who is left in its urn, and how it ended.</summary>
public sealed record DrawRoundView(
    int Index,
    int Prize,
    string? PrizeName,
    Guid? UnitId,
    string? UnitName,
    int Left,
    int LeftChances,
    DrawWinner? Winner,
    bool Skipped,
    IReadOnlyList<string> Absent);
