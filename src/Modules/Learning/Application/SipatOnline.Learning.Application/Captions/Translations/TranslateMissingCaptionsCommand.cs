namespace SipatOnline.Learning.Application.Captions.Translations;

/// <summary>"Traduzir legendas": every video with Portuguese subtitles and no translation yet.</summary>
public sealed record TranslateMissingCaptionsCommand(string Language);
