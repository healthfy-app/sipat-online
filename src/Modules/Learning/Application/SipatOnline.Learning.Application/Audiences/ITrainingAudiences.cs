using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Audiences;

namespace SipatOnline.Learning.Application.Audiences;

/// <summary>Who each training of a company is for, and the groups and people of the company it can name.</summary>
public interface ITrainingAudiences
{
    /// <summary>The audience of each training asked for; one with no group comes as the whole company.</summary>
    Task<IReadOnlyDictionary<Guid, TrainingAudience>> OfAsync(Guid tenantId, IReadOnlyCollection<Guid> sipatIds, CancellationToken token);

    /// <summary>How many of <paramref name="unitIds"/> are active units of the company.</summary>
    Task<int> ActiveUnitsAsync(Guid tenantId, IReadOnlyCollection<Guid> unitIds, CancellationToken token);

    /// <summary>How many of <paramref name="sectorIds"/> are active sectors of the company.</summary>
    Task<int> ActiveSectorsAsync(Guid tenantId, IReadOnlyCollection<Guid> sectorIds, CancellationToken token);

    /// <summary>
    /// Makes the groups of the training exactly <paramref name="wanted"/>: the ones that go are removed, the new ones
    /// added. Kept at the commit of the caller's transaction. False when nothing changes.
    /// </summary>
    Task<bool> ReplaceAsync(Guid tenantId, Guid sipatId, IReadOnlyCollection<AudienceTarget> wanted, CancellationToken token);

    /// <summary>Where each active person of the company in <paramref name="scope"/> is.</summary>
    Task<IReadOnlyList<PlacedPerson>> PeopleAsync(Guid tenantId, PeopleScope scope, CancellationToken token);

    /// <summary>A page of these people of the company, by name.</summary>
    Task<Page<PersonInPlace>> NamedAsync(Guid tenantId, IReadOnlyCollection<Guid> people, ListAsked list, CancellationToken token);
}
