namespace SipatOnline.Learning.Domain.Dubs;

/// <summary>One person of a video, numbered from 1 as they come in, and the voice they are dubbed in.</summary>
public sealed record CastMember(int Number, DubRole Role);
