namespace SipatOnline.Learning.Application.Dubs;

/// <summary>"Trocar para voz masculina": one person of the video in another voice, and the dub made again.</summary>
/// <param name="Person">The number of the person, from 1.</param>
/// <param name="Voice">"female" or "male".</param>
public sealed record RecastPersonCommand(Guid VideoId, string Language, int Person, string? Voice);
