namespace SipatOnline.Learning.Application.Captions;

/// <summary>Pauses or resumes the queue; the video being captioned at that moment still finishes.</summary>
public sealed record PauseCaptionsCommand(bool Paused);
