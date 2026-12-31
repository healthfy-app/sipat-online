using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Draws.Urns;

/// <summary>Who is behind the numbers of a draw that started, by name: everyone of its urn, or who can still be drawn in a round.</summary>
public sealed class ListDrawUrn(DrawAccess access, IDrawDirectory directory) : IUseCase<DrawUrnQuery, Page<UrnPerson>>
{
    public async Task<Result<Page<UrnPerson>>> HandleAsync(DrawUrnQuery query, CancellationToken cancellationToken)
    {
        var manager = await access.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return manager.Error;
        var draw = await access.DrawAsync(manager.Value, query.DrawId, cancellationToken);
        if (!draw.IsSuccess) return draw.Error;

        var entries = query.Round is { } asked ? [.. draw.Value.Rounds().Where(round => round.Index == asked).SelectMany(draw.Value.Urn)] : draw.Value.Entries;
        var people = await directory.PeopleAsync(manager.Value.Company.Value, [.. entries.Select(entry => entry.PersonId)], cancellationToken);
        return Result<Page<UrnPerson>>.Success(UrnList.Of(entries.Select(entry => UrnPerson.Of(entry, people.GetValueOrDefault(entry.PersonId))), query.List));
    }
}
