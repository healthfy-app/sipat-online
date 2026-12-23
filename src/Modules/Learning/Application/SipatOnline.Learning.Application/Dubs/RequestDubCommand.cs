namespace SipatOnline.Learning.Application.Dubs;

/// <summary>"Dublar em espanhol": the dub of one video to the queue (again, when it has one).</summary>
/// <param name="Voice">"female" (the usual) or "male".</param>
public sealed record RequestDubCommand(Guid VideoId, string Language, string? Voice);
