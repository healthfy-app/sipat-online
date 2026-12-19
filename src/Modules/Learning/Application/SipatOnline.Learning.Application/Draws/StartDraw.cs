using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>
/// Starts a draw: the urn is fixed now, with who the rule puts in it and their chances, so the record shows who could win.
/// A training has as many draws as wanted, one after the other: another one for the same units is refused only while one
/// made by hand still runs.
/// </summary>
public sealed class StartDraw(DrawAccess access, DrawUrn urn, IDrawStore store, DrawReading reading, TimeProvider clock)
    : IUseCase<StartDrawCommand, DrawView>
{
    public async Task<Result<DrawView>> HandleAsync(StartDrawCommand command, CancellationToken cancellationToken)
    {
        var manager = await access.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<DrawView>.Failure(manager.Error);
        var called = DrawRules.Name(command.Name);
        if (called.Length > DrawRules.MaxScheduledName) return Result<DrawView>.Failure(DrawErrors.ScheduleNameInvalid);
        var names = DrawRules.PrizeNames(command.PrizeNames);
        if (names.Any(name => name.Length is 0 or > DrawRules.MaxPrizeName)) return Result<DrawView>.Failure(DrawErrors.PrizeNameInvalid);
        var prizes = names.Count > 0 ? names.Count : command.Prizes;
        if (prizes is < 1 or > DrawRules.MaxPrizes) return Result<DrawView>.Failure(DrawErrors.PrizesInvalid);
        var photos = new List<DrawPhoto>();
        foreach (var (sent, index) in (command.PrizePhotos ?? []).Select((sent, index) => (sent, index)))
        {
            if (string.IsNullOrWhiteSpace(sent)) continue;
            if (index >= prizes || sent.Length > DrawRules.MaxPhotoBytes * 4 / 3 + 4) return Result<DrawView>.Failure(DrawErrors.PhotoInvalid);
            byte[] data;
            try { data = Convert.FromBase64String(sent); }
            catch (FormatException) { return Result<DrawView>.Failure(DrawErrors.PhotoInvalid); }
            if (data.Length > DrawRules.MaxPhotoBytes || DrawRules.PhotoType(data) is not { } type) return Result<DrawView>.Failure(DrawErrors.PhotoInvalid);
            photos.Add(new DrawPhoto(index + 1, data, type));
        }

        var units = (command.UnitIds ?? []).Distinct().ToArray();
        if (command.Mode == DrawMode.Unit && units.Length == 0) return Result<DrawView>.Failure(DrawErrors.UnitsRequired);
        if (!manager.Value.Owns(units)) return Result<DrawView>.Failure(DrawErrors.UnitsOutOfReach);

        var tenantId = manager.Value.Company.Value;
        var existing = await store.ListAsync(tenantId, command.SipatEventId, cancellationToken);
        // one by hand at a time for the same people; the ones set ahead are apart, and the ones already published stay as they are
        if (existing.Any(draw => !draw.IsScheduled && draw.Status == DrawStatus.Running && (draw.UnitIds.Count == 0 || units.Length == 0 || draw.UnitIds.Intersect(units).Any())))
        {
            return Result<DrawView>.Failure(DrawErrors.AlreadyDrawn);
        }

        var candidates = await urn.CandidatesAsync(manager.Value, command.SipatEventId, units.Length == 0 ? PeopleScope.Everyone : PeopleScope.Of(units),
            cancellationToken);
        if (!candidates.IsSuccess) return Result<DrawView>.Failure(candidates.Error);
        var entries = candidates.Value
            .Where(candidate => DrawRules.Eligible(candidate.DaysDone, candidate.DaysTotal, command.Rule))
            .Select(candidate => new DrawEntry(candidate.Person.PersonId, candidate.Person.UnitId, candidate.DaysDone,
                DrawRules.Weight(candidate.DaysDone, command.Chances)))
            .ToArray();
        if (entries.Length == 0) return Result<DrawView>.Failure(DrawErrors.EmptyPool);

        var draw = new PrizeDraw(Guid.NewGuid(), tenantId, command.SipatEventId, command.Mode, command.Rule, command.Chances, prizes, units,
            DrawStatus.Running, clock.GetUtcNow(), access.Who, null, entries, [], names, DrawRules.UrnCode(entries), photos.Select(photo => photo.Prize).ToArray(),
            called.Length == 0 ? null : called);
        await store.AddAsync(draw, photos, cancellationToken);
        await access.AuditAsync(manager.Value, draw.Id, "started", cancellationToken);
        return Result<DrawView>.Success(await reading.ViewAsync(tenantId, draw, cancellationToken));
    }
}
