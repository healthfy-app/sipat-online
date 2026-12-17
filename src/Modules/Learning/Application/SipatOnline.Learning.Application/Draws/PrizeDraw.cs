namespace SipatOnline.Learning.Application.Draws;

/// <summary>
/// An end-of-training prize draw of one company. <see cref="UnitIds"/> are the units in it; none is the whole company,
/// with who has no unit. The urn (<see cref="Entries"/>) is fixed when it starts, so the record shows who could win.
/// </summary>
public sealed record PrizeDraw(
    Guid Id,
    Guid TenantId,
    Guid SipatEventId,
    DrawMode Mode,
    DrawRule Rule,
    DrawChances Chances,
    int Prizes,
    IReadOnlyList<Guid> UnitIds,
    DrawStatus Status,
    DateTimeOffset CreatedAt,
    string CreatedBy,
    DateTimeOffset? PublishedAt,
    IReadOnlyList<DrawEntry> Entries,
    IReadOnlyList<DrawPick> Picks);
