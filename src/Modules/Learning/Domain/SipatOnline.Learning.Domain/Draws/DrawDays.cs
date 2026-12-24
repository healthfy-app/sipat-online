namespace SipatOnline.Learning.Domain.Draws;

/// <summary>
/// The days of a training somebody finished, of the ones given to them that count for a draw: what says whether they go
/// into its urn, and with how many chances.
/// </summary>
public readonly record struct DrawDays(int Done, int Total)
{
    /// <summary>Whether the rule puts them in the urn. Who was given no day is never in it.</summary>
    public bool Meet(DrawRule rule) => Total > 0 && rule switch
    {
        DrawRule.Completed => Done >= Total,
        DrawRule.Half => Done > 0 && Done * 2 >= Total,
        _ => true,
    };

    public int Chances(DrawChances chances) => chances == DrawChances.PerDay ? Math.Max(1, Done) : 1;
}
