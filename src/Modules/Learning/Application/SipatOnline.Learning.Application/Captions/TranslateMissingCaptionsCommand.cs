namespace SipatOnline.Learning.Application.Captions;

/// <summary>"Traduzir legendas": every video with Portuguese subtitles and no translation yet.</summary>
public sealed record TranslateMissingCaptionsCommand(string Language);
