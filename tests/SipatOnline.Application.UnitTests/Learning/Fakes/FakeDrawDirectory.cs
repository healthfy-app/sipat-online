using SipatOnline.Learning.Application.Draws;
using SipatOnline.Learning.Application.Draws.Board;
using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>A company with the draw on and these active people.</summary>
internal sealed class FakeDrawDirectory(params DrawPerson[] people) : IDrawDirectory
{
    /// <summary>Its published trainings, for a test that reads them.</summary>
    public IReadOnlyList<DrawTraining>? Trainings { get; init; }

    /// <summary>Its units, for a test that reads their names.</summary>
    public IReadOnlyList<DrawUnit>? Units { get; init; }

    public Task<bool> IsOnAsync(Guid tenantId, CancellationToken cancellationToken) => Task.FromResult(true);

    public Task<IReadOnlyList<DrawTraining>> TrainingsAsync(Guid tenantId, CancellationToken cancellationToken) =>
        Task.FromResult(Trainings ?? throw new NotSupportedException());

    public Task<IReadOnlyList<DrawUnit>> UnitsAsync(Guid tenantId, CancellationToken cancellationToken) => Task.FromResult(Units ?? throw new NotSupportedException());

    public Task<IReadOnlyDictionary<Guid, DrawPerson>> PeopleAsync(Guid tenantId, IReadOnlyCollection<Guid> personIds, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<Guid, DrawPerson>>(people.Where(person => personIds.Contains(person.PersonId)).ToDictionary(person => person.PersonId));
}
