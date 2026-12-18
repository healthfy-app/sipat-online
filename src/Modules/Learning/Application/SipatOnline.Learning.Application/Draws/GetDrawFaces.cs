using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>
/// The faces the draw's show passes by before stopping on each winner: the winners and, around them, up to
/// <see cref="Shown"/> people of the urn (the ones with a picture first), in a shuffled order.
/// </summary>
public sealed class GetDrawFaces(DrawAccess access, IDrawDirectory directory) : IUseCase<DrawFacesQuery, IReadOnlyList<DrawFace>>
{
    public const int Shown = 60;

    public async Task<Result<IReadOnlyList<DrawFace>>> HandleAsync(DrawFacesQuery query, CancellationToken cancellationToken)
    {
        var manager = await access.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<IReadOnlyList<DrawFace>>.Failure(manager.Error);
        var draw = await access.DrawAsync(manager.Value, query.DrawId, cancellationToken);
        if (!draw.IsSuccess) return Result<IReadOnlyList<DrawFace>>.Failure(draw.Error);
        var people = await directory.PeopleAsync(manager.Value.Company.Value, draw.Value.Entries.Select(entry => entry.PersonId).ToArray(), cancellationToken);
        var winners = draw.Value.Picks.Where(pick => pick.PersonId is not null).Select(pick => pick.PersonId!.Value).ToHashSet();
        IReadOnlyList<DrawFace> faces = people.Values
            .OrderByDescending(person => winners.Contains(person.PersonId)).ThenByDescending(person => person.Picture is not null).ThenBy(_ => Random.Shared.Next())
            .Take(Math.Max(Shown, winners.Count))
            .OrderBy(_ => Random.Shared.Next())
            .Select(person => new DrawFace(person.PersonId, person.Name, person.UnitName, person.Picture))
            .ToArray();
        return Result<IReadOnlyList<DrawFace>>.Success(faces);
    }
}
