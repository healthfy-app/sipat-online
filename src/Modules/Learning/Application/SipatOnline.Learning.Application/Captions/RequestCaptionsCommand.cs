namespace SipatOnline.Learning.Application.Captions;

/// <summary>"Legendar este vídeo": to the front of the queue (again, when it already has subtitles).</summary>
public sealed record RequestCaptionsCommand(Guid VideoId);
