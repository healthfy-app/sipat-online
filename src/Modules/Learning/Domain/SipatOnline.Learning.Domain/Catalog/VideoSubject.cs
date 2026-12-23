namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>An assunto: what a video or a game of the library is about, like a genre. It only helps to find them.</summary>
public sealed record VideoSubject(Guid Id, string Name);
