namespace SipatOnline.Learning.Application.Captions.Work;

/// <summary>"Passar na frente": what a video waits for in the queue goes before everything else.</summary>
/// <param name="Language">The language of the item; Portuguese when none is said.</param>
/// <param name="Dub">Its dub, not its subtitles.</param>
public sealed record PutInQueueFrontCommand(Guid VideoId, string? Language, bool Dub);
