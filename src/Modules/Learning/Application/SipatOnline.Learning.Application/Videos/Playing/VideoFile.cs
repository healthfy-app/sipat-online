namespace SipatOnline.Learning.Application.Videos.Playing;

/// <summary>A video file as it comes in the API's form, with the type and the size the sender says it has.</summary>
public sealed record VideoFile(Stream Content, string ContentType, long SizeBytes);
