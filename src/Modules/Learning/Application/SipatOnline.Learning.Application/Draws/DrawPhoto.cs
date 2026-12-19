namespace SipatOnline.Learning.Application.Draws;

/// <summary>The photo of a prize (1 is the first), as it was sent: PNG, JPEG or WebP.</summary>
public sealed record DrawPhoto(int Prize, byte[] Data, string ContentType);
