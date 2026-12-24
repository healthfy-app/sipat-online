using SipatOnline.Learning.Application.Draws.Board;
using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>What the draw reads of the rest of the company: whether it is on, its trainings, units and people.</summary>
public interface IDrawDirectory
{
    /// <summary>The operation turned the draw on for the company. It starts off.</summary>
    Task<bool> IsOnAsync(Guid tenantId, CancellationToken cancellationToken);

    Task<IReadOnlyList<DrawTraining>> TrainingsAsync(Guid tenantId, CancellationToken cancellationToken);

    Task<IReadOnlyList<DrawUnit>> UnitsAsync(Guid tenantId, CancellationToken cancellationToken);

    /// <summary>The active people among these, with their unit and sector; who is inactive or of another company is not returned.</summary>
    Task<IReadOnlyDictionary<Guid, DrawPerson>> PeopleAsync(Guid tenantId, IReadOnlyCollection<Guid> personIds, CancellationToken cancellationToken);
}
