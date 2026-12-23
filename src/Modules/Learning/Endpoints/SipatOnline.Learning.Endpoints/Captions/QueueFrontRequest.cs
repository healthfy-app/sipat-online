namespace SipatOnline.Learning.Endpoints.Captions;

/// <summary>What goes to the front of the queue: the dub (<paramref name="Dub"/>) or the subtitles in <paramref name="Language"/> (Portuguese when empty).</summary>
public sealed record QueueFrontRequest(string? Language, bool Dub);
