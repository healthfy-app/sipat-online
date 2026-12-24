namespace SipatOnline.Learning.Application.Draws;

/// <summary>
/// A prize draw of one company in a training. <see cref="UnitIds"/> are the units in it; none is the whole company,
/// with who has no unit. The urn (<see cref="Entries"/>) is fixed when it starts, so the record shows who could win. <see cref="UrnCode"/> is the fingerprint of the urn
/// taken then. <see cref="PrizeNames"/> say what each prize is (1st, 2nd...), when the one who
/// runs it said it. <see cref="PhotoPrizes"/> are the prizes that have a photo. A draw set ahead has its <see cref="Name"/>, its
/// <see cref="Time"/> (Brasília) and, once it was put on one, the <see cref="DayId"/> of the training's day it is held on; it waits
/// <see cref="DrawStatus.Scheduled"/>, with no urn, until the platform draws it at that hour of that day. A draw made by hand
/// may have a <see cref="Name"/> too.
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
    /// <summary>Set ahead with an hour (the platform draws it, once it is on a day), not drawn by hand.</summary>
    public bool IsScheduled => Time is not null;

    /// <summary>Whether its urn is of someone in this unit: the whole company's is of everyone, even of who is in no unit.</summary>
    public bool IsFor(Guid? unitId) => UnitIds.Count == 0 || (unitId is { } unit && UnitIds.Contains(unit));

    /// <summary>
    /// Whether the participants hear of it. One set ahead that is on no day yet (or whose day left the training) has no
    /// moment, so it is not announced; one given up is as if it had never been.
    /// </summary>
    public bool IsTold(DateTimeOffset? scheduledAt) => Status != DrawStatus.Cancelled && (Status != DrawStatus.Scheduled || scheduledAt is not null);
}
