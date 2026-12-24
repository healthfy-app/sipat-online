namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>A game between the videos of a training.</summary>
/// <param name="AfterVideoCount">After how many of the training's videos it opens (0: before the first).</param>
/// <param name="Order">Its turn among the games that open at the same point.</param>
/// <param name="OpensLessonId">
/// The Título it opens, before that Título's first video. The count alone would leave it at the end of the Título before.
/// None for every other game, and for one that opens the first Título: that one comes before every video.
/// </param>
public sealed record GridGame(Guid ModuleId, int AfterVideoCount, int Order, Guid? OpensLessonId = null);
