using SipatOnline.Learning.Domain.Quality;

namespace SipatOnline.Learning.Application.Quality.Viewers;

/// <summary>
/// The sessions behind a number: the ones whose <paramref name="Trait"/> is this <paramref name="Value"/> (none: the ones the player did
/// not say it of), and only the ones with this trouble. Without a trait or a trouble, every session.
/// </summary>
public sealed record SessionCut(SessionTrait? Trait, string? Value, PlaybackTrouble? Trouble);
