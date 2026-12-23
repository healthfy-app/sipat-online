namespace SipatOnline.Infrastructure.Learning;

/// <summary>A public video: its address, its type and its length.</summary>
public sealed record SampleVideo(string Url, string ContentType, long DurationMilliseconds);
