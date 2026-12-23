namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>A game between the videos of a training.</summary>
/// <param name="AfterVideoCount">After how many of the training's videos it opens (0: before the first).</param>
/// <param name="Order">Its turn among the games that open at the same point.</param>
public sealed record GridGame(Guid ModuleId, int AfterVideoCount, int Order);
