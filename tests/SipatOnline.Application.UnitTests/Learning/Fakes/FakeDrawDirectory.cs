using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Draws;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>A company with the draw on and these active people.</summary>
internal sealed class FakeDrawDirectory(params DrawPerson[] people) : IDrawDirectory
{
    public Task<bool> IsOnAsync(Guid tenantId, CancellationToken cancellationToken) => Task.FromResult(true);

    public Task<IReadOnlyList<DrawTraining>> TrainingsAsync(Guid tenantId, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<IReadOnlyList<DrawUnit>> UnitsAsync(Guid tenantId, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<IReadOnlyDictionary<Guid, DrawPerson>> PeopleAsync(Guid tenantId, IReadOnlyCollection<Guid> personIds, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<Guid, DrawPerson>>(people.Where(person => personIds.Contains(person.PersonId)).ToDictionary(person => person.PersonId));
}
