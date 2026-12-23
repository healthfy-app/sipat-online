namespace SipatOnline.Learning.Application.Captions;

/// <param name="Disabled">Off, the player stops showing them (the file stays); false turns them back on.</param>
public sealed record DisableCaptionsCommand(Guid VideoId, bool Disabled, string Language = CaptionLanguages.Portuguese);
