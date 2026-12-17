namespace SipatOnline.Learning.Application.Draws;

public sealed record DrawPreviewQuery(Guid SipatEventId, DrawRule Rule, DrawChances Chances);
