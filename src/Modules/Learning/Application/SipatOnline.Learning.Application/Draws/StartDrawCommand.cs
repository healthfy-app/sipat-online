namespace SipatOnline.Learning.Application.Draws;

/// <summary>A draw to start: the training, how it is split, the rule, the chances, the prizes of each urn and the units in it (none: the whole company); with
/// <paramref name="PrizeNames"/>, what each prize is, and there are as many prizes as names. <paramref name="PrizePhotos"/>: the photo of each
/// prize in the same order, in base64, or empty for none.</summary>
public sealed record StartDrawCommand(Guid SipatEventId, DrawMode Mode, DrawRule Rule, DrawChances Chances, int Prizes, IReadOnlyList<Guid>? UnitIds,
    IReadOnlyList<string>? PrizeNames = null,
    IReadOnlyList<string?>? PrizePhotos = null);
