namespace SipatOnline.Learning.Application.Draws;

/// <summary>A draw to start: the training, how it is split, the rule, the chances, the prizes of each urn and the units in it (none: the whole company).</summary>
public sealed record StartDrawCommand(Guid SipatEventId, DrawMode Mode, DrawRule Rule, DrawChances Chances, int Prizes, IReadOnlyList<Guid>? UnitIds);
