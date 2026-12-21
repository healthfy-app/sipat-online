namespace SipatOnline.Learning.Application.Conversion;

/// <summary>What a new upload became: with or without its 1080p, the size of its 720p and how long it plays.</summary>
public sealed record ConvertedVideo(bool HasFhd1080, long SizeBytes, long? DurationMilliseconds);
