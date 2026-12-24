namespace SipatOnline.Learning.Application.Dubs;

/// <summary>The dubbed sound of a video, for the operation to listen to.</summary>
public sealed record GetDubQuery(Guid VideoId, string Language, bool ThroughServer);
