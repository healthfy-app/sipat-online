namespace SipatOnline.Learning.Application.Draws;

/// <summary>
/// A prize draw of one company in a training. <see cref="UnitIds"/> are the units in it; none is the whole company,
/// with who has no unit. The urn (<see cref="Entries"/>) is fixed when it starts, so the record shows who could win. <see cref="UrnCode"/> is the fingerprint of the urn
/// taken then. <see cref="PrizeNames"/> say what each prize is (1st, 2nd...), when the one who
/// runs it said it. <see cref="PhotoPrizes"/> are the prizes that have a photo. A draw set ahead has its <see cref="Name"/>, the
/// <see cref="DayId"/> of the training's day it is held on and its <see cref="Time"/> (Brasília); it waits
/// <see cref="DrawStatus.Scheduled"/>, with no urn, until the platform draws it at that hour.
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
    IReadOnlyList<DrawPick> Picks,
    IReadOnlyList<string> PrizeNames,
    string UrnCode,
    IReadOnlyList<int> PhotoPrizes,
    string? Name = null,
    Guid? DayId = null,
    TimeOnly? Time = null)
{
    /// <summary>Set ahead on a day and an hour (drawn by the platform), not drawn by hand.</summary>
    public bool IsScheduled => DayId is not null && Time is not null;
}
