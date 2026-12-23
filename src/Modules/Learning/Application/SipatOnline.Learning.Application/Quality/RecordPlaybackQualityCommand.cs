namespace SipatOnline.Learning.Application.Quality;

/// <summary>How a video played for the participant, as their browser saw it.</summary>
public sealed record RecordPlaybackQualityCommand(Guid TrackId, PlaybackQualityRequest Report);
