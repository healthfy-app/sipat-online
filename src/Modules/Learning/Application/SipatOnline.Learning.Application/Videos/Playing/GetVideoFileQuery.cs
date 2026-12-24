namespace SipatOnline.Learning.Application.Videos.Playing;

/// <param name="Quality">The version asked for ("480p", "720p", "1080p"); none is the 720p every video has.</param>
/// <param name="ThroughServer">The player could not reach the storage and asks for the file through the API: no link is given.</param>
public sealed record GetVideoFileQuery(Guid VideoId, string? Quality, bool ThroughServer);
