using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>A prize as the screens show it: its place, its name when given, and the address of its photo when it has one.</summary>
public sealed record DrawPrizeView(int Prize, string? Name, string? Photo)
{
    /// <summary>Every prize of a draw, with its photo under <paramref name="draws"/> (<see cref="DrawAddresses"/>).</summary>
    public static IReadOnlyList<DrawPrizeView> Of(PrizeDraw draw, string draws) =>
        Enumerable.Range(1, draw.Prizes)
            .Select(prize => new DrawPrizeView(prize, draw.PrizeName(prize), draw.PhotoPrizes.Contains(prize) ? DrawAddresses.Photo(draws, draw.Id, prize) : null))
            .ToArray();
}
