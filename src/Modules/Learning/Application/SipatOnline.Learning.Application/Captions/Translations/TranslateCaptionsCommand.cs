namespace SipatOnline.Learning.Application.Captions.Translations;

/// <summary>"Traduzir para espanhol": the translation of one video to the queue (again, when it has one).</summary>
public sealed record TranslateCaptionsCommand(Guid VideoId, string Language);
