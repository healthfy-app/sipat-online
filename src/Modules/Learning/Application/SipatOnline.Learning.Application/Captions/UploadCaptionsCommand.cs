namespace SipatOnline.Learning.Application.Captions;

/// <param name="Content">The .vtt as it was sent, read only when the language is one there are subtitles in.</param>
public sealed record UploadCaptionsCommand(Guid VideoId, string Language, Stream Content);
