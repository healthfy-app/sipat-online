namespace SipatOnline.Learning.Endpoints.Programs;

/// <summary>A game of the day opens after <paramref name="AfterVideo"/> of the day's videos (0: before the first).</summary>
public sealed record ProgramGamePlaceDto(Guid GameId, int AfterVideo);
