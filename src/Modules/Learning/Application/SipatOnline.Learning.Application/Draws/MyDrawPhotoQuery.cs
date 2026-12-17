namespace SipatOnline.Learning.Application.Draws;

/// <summary>The photo of a prize, asked by a participant.</summary>
public sealed record MyDrawPhotoQuery(Guid DrawId, int Prize);
