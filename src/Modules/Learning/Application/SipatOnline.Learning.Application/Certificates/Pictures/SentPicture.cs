namespace SipatOnline.Learning.Application.Certificates.Pictures;

/// <summary>One picture of the template as the screen sends it: a new one in base64, or the current one removed.</summary>
public sealed record SentPicture(string? Base64, bool Remove);
