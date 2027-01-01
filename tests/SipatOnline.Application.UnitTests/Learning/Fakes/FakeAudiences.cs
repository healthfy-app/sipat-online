using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Audiences;
using SipatOnline.Learning.Domain.Audiences;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The people of a company, by name, and where each is.</summary>
internal sealed class FakeAudiences : ITrainingAudiences
{
    private readonly Dictionary<Guid, string> names = [];
    private readonly List<PlacedPerson> placed = [];

    public void Add(string name, Guid? unit, Guid? sector)
    {
        var person = new PlacedPerson(Guid.NewGuid(), unit, sector);
        names[person.Id] = name;
        placed.Add(person);
    }

    public Task<IReadOnlyList<PlacedPerson>> PeopleAsync(Guid tenantId, PeopleScope scope, CancellationToken token) =>
        Task.FromResult<IReadOnlyList<PlacedPerson>>(placed.Where(person => scope.Includes(person.UnitId)).ToArray());

    public Task<Page<PersonInPlace>> NamedAsync(Guid tenantId, IReadOnlyCollection<Guid> people, ListAsked list, CancellationToken token) =>
        Task.FromResult(list.Page.Of(people.Select(id => new PersonInPlace(id, names[id], names[id], null, null)).OrderBy(person => person.Person).ToArray(), people.Count));

    public Task<IReadOnlyDictionary<Guid, TrainingAudience>> OfAsync(Guid tenantId, IReadOnlyCollection<Guid> sipatIds, CancellationToken token) => throw new NotSupportedException();

    public Task<int> ActiveUnitsAsync(Guid tenantId, IReadOnlyCollection<Guid> unitIds, CancellationToken token) => throw new NotSupportedException();

    public Task<int> ActiveSectorsAsync(Guid tenantId, IReadOnlyCollection<Guid> sectorIds, CancellationToken token) => throw new NotSupportedException();

    public Task<bool> ReplaceAsync(Guid tenantId, Guid sipatId, IReadOnlyCollection<AudienceTarget> wanted, CancellationToken token) => throw new NotSupportedException();
}
