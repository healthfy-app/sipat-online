namespace SipatOnline.Learning.Application.Catalog.Covers;

/// <summary>A picture as it was sent: its content, and the type and size its sender says it has.</summary>
public sealed record CoverFile(Stream Content, string ContentType, long SizeBytes);
