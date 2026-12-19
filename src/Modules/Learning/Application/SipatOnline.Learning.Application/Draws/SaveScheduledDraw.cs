using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Programs;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>
/// Sets a draw ahead in a training, at an hour, with its rules and prizes, or changes one that still waits: on a day of it,
/// or on none yet (it is kept, and is put on a day later). Who changes the training does it, with the draw on; a training has
/// up to <see cref="DrawRules.MaxScheduled"/> of them. The urn is not fixed now: the platform fixes it and draws the winners at the hour.
/// </summary>
public sealed class SaveScheduledDraw(DrawAccess access, ProgramAccess programs, IDrawStore store, IScheduledDrawStore scheduled, DrawSchedule schedule, DrawReading reading)
    : IUseCase<SaveScheduledDrawCommand, DrawView>
{
    public async Task<Result<DrawView>> HandleAsync(SaveScheduledDrawCommand command, CancellationToken cancellationToken)
    {
        var name = DrawRules.Name(command.Name);
        if (name.Length is 0 or > DrawRules.MaxScheduledName) return Result<DrawView>.Failure(DrawErrors.ScheduleNameInvalid);
        if (!TimeOnly.TryParseExact((command.Time ?? string.Empty).Trim(), "HH:mm", System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var time))
        {
            return Result<DrawView>.Failure(DrawErrors.ScheduleTimeInvalid);
        }

        var manager = await access.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<DrawView>.Failure(manager.Error);
        var training = await programs.FindAsync(command.SipatEventId, changes: true, cancellationToken);
        if (!training.IsSuccess) return Result<DrawView>.Failure(training.Error);
        var tenantId = manager.Value.Company.Value;

        var units = (command.UnitIds ?? []).Distinct().ToArray();
        if (command.Mode == DrawMode.Unit && units.Length == 0) return Result<DrawView>.Failure(DrawErrors.UnitsRequired);
        if (!manager.Value.Owns(units)) return Result<DrawView>.Failure(DrawErrors.UnitsOutOfReach);

        var existing = await store.ListAsync(tenantId, command.SipatEventId, cancellationToken);
        PrizeDraw? before = null;
        if (command.Id is { } id)
        {
            before = existing.FirstOrDefault(item => item.Id == id && manager.Value.Owns(item.UnitIds));
            if (before is null) return Result<DrawView>.Failure(DrawErrors.NotFound);
            if (before.Status != DrawStatus.Scheduled) return Result<DrawView>.Failure(DrawErrors.ScheduleDrawn);
        }
        else if (existing.Count(item => item.IsScheduled) >= DrawRules.MaxScheduled)
        {
            return Result<DrawView>.Failure(DrawErrors.ScheduleFull);
        }

        var keptPhotos = new Dictionary<int, DrawPhoto>();
        if (before is not null)
        {
            foreach (var prize in before.PhotoPrizes)
            {
                if (await store.PhotoAsync(tenantId, before.Id, prize, cancellationToken) is { } photo) keptPhotos[prize] = photo;
            }
        }

        var prizes = DrawPrizes.Read(command.PrizeNames, 0, command.PrizePhotos, prize => keptPhotos.GetValueOrDefault(prize));
        if (!prizes.IsSuccess) return Result<DrawView>.Failure(prizes.Error);
        if (prizes.Value.Names.Count == 0) return Result<DrawView>.Failure(DrawErrors.PrizeNameInvalid);

        var days = await schedule.DaysAsync(command.SipatEventId, cancellationToken);
        // with no day it is kept as it is, to be put on one later: only then are the day and the moment looked at
        if (command.DayId is { } dayId)
        {
            if (!days.TryGetValue(dayId, out var day)) return Result<DrawView>.Failure(DrawErrors.ScheduleDayInvalid);
            if (day.Date is null) return Result<DrawView>.Failure(DrawErrors.ScheduleDayUndated);
        }

        var draw = new PrizeDraw(before?.Id ?? Guid.NewGuid(), tenantId, command.SipatEventId, command.Mode, command.Rule, command.Chances,
            prizes.Value.Count, units, DrawStatus.Scheduled, before?.CreatedAt ?? access.Now, before?.CreatedBy ?? access.Who, null, [], [],
            prizes.Value.Names, string.Empty, prizes.Value.Photos.Select(photo => photo.Prize).ToArray(), name, command.DayId, time);
        if (DrawSchedule.At(draw, days) <= access.Now) return Result<DrawView>.Failure(DrawErrors.SchedulePast);

        await scheduled.SaveScheduledAsync(draw, prizes.Value.Photos, cancellationToken);
        await access.AuditAsync(manager.Value, draw.Id, before is null ? "scheduled" : "rescheduled", cancellationToken);
        return Result<DrawView>.Success(await reading.ViewAsync(tenantId, draw, cancellationToken));
    }
}
