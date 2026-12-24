namespace SipatOnline.Learning.Application.Dubs;

/// <summary>"Dublar em espanhol": the dub of one video to the queue (again, when it has one).</summary>
/// <param name="Voice">"each" (the usual), a voice for each person; "female" or "male", one for everybody.</param>
public sealed record RequestDubCommand(Guid VideoId, string Language, string? Voice);
