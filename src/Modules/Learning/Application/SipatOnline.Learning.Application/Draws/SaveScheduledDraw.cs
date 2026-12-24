using System.Globalization;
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
        if (!TimeOnly.TryParseExact((command.Time ?? string.Empty).Trim(), "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
            return Result<DrawView>.Failure(DrawErrors.ScheduleTimeInvalid);

        var manager = await access.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<DrawView>.Failure(manager.Error);
        var training = await programs.FindAsync(command.SipatEventId, changes: true, cancellationToken);
        if (!training.IsSuccess) return Result<DrawView>.Failure(training.Error);

        var units = (command.UnitIds ?? []).Distinct().ToArray();
        if (command.Mode == DrawMode.Unit && units.Length == 0) return Result<DrawView>.Failure(DrawErrors.UnitsRequired);
        if (!manager.Value.Owns(units)) return Result<DrawView>.Failure(DrawErrors.UnitsOutOfReach);

        var tenantId = manager.Value.Company.Value;
        var asked = new PrizeDraw(Guid.NewGuid(), tenantId, command.SipatEventId, command.Mode, command.Rule, command.Chances, 0, units,
            DrawStatus.Scheduled, access.Now, access.Who, null, [], [], [], string.Empty, [], name, command.DayId, time);
        var saved = await access.ChangeAsync(
            manager.Value, command.Id is null ? "scheduled" : "rescheduled", token => SaveAsync(manager.Value, asked, command, token), cancellationToken);
        return saved.IsSuccess
            ? Result<DrawView>.Success(await reading.ViewAsync(tenantId, saved.Value, cancellationToken))
            : Result<DrawView>.Failure(saved.Error);
    }

    private async Task<Result<PrizeDraw>> SaveAsync(DrawManager manager, PrizeDraw draw, SaveScheduledDrawCommand command, CancellationToken cancellationToken)
    {
        await store.HoldTrainingAsync(draw.SipatEventId, cancellationToken);
        // found again now that nobody deletes it: whoever was may have just done it, and a draw is never left without its training
        var training = await programs.FindAsync(draw.SipatEventId, changes: true, cancellationToken);
        if (!training.IsSuccess) return training.Error;
        var waiting = await WaitingAsync(manager, draw, command.Id, cancellationToken);
        if (!waiting.IsSuccess) return waiting.Error;
        var before = waiting.Value.Draw;

        var prizes = DrawPrizes.Read(command.PrizeNames, 0, command.PrizePhotos, await PhotosAsync(before, cancellationToken));
        if (!prizes.IsSuccess) return prizes.Error;
        if (prizes.Value.Names.Count == 0) return DrawErrors.PrizeNameInvalid;

        var days = await schedule.DaysAsync(draw.SipatEventId, cancellationToken);
        // with no day it is kept as it is, to be put on one later: only then are the day and the moment looked at
        if (draw.DayId is { } dayId)
        {
            if (!days.TryGetValue(dayId, out var day)) return DrawErrors.ScheduleDayInvalid;
            if (day.Date is null) return DrawErrors.ScheduleDayUndated;
        }

        draw = draw with
        {
            Id = before?.Id ?? draw.Id,
            CreatedAt = before?.CreatedAt ?? draw.CreatedAt,
            CreatedBy = before?.CreatedBy ?? draw.CreatedBy,
            Prizes = prizes.Value.Count,
            PrizeNames = prizes.Value.Names,
            PhotoPrizes = prizes.Value.Photos.Select(photo => photo.Prize).ToArray(),
        };
        if (DrawSchedule.At(draw, days) <= access.Now) return DrawErrors.SchedulePast;

        await scheduled.SaveScheduledAsync(draw, prizes.Value.Photos, cancellationToken);
        return Result<PrizeDraw>.Success(draw);
    }

    /// <summary>The draw being changed, held so the platform does not draw it meanwhile; none for a new one, while there is room for it.</summary>
    private async Task<Result<WaitingDraw>> WaitingAsync(DrawManager manager, PrizeDraw draw, Guid? id, CancellationToken cancellationToken)
    {
        var existing = await store.ListAsync(draw.TenantId, draw.SipatEventId, cancellationToken);
        if (id is null)
            return existing.Count(item => item.IsScheduled) < DrawRules.MaxScheduled ? Result<WaitingDraw>.Success(new WaitingDraw(null)) : DrawErrors.ScheduleFull;

        if (!existing.Any(item => item.Id == id && manager.Owns(item.UnitIds))) return DrawErrors.NotFound;
        return await scheduled.HoldAsync(draw.TenantId, id.Value, cancellationToken) is { } held
            ? Result<WaitingDraw>.Success(new WaitingDraw(held))
            : DrawErrors.ScheduleDrawn;
    }

    /// <summary>The photos the draw already had, by the place of their prize, for the prizes that keep theirs.</summary>
    private async Task<Func<int, DrawPhoto?>> PhotosAsync(PrizeDraw? before, CancellationToken cancellationToken)
    {
        var photos = new Dictionary<int, DrawPhoto>();
        foreach (var prize in before?.PhotoPrizes ?? [])
        {
            if (await store.PhotoAsync(before!.TenantId, before.Id, prize, cancellationToken) is { } photo) photos[prize] = photo;
        }

        return prize => photos.GetValueOrDefault(prize);
    }

    private sealed record WaitingDraw(PrizeDraw? Draw);
}
