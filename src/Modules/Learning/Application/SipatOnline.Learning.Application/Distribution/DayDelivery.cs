using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Programs.Launching;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Distribution;

/// <summary>
/// Delivers the days of a training: each becomes a track with its videos, and each game of the day opens after the video
/// the editor put it after. Safe to repeat: each day is brought to what it has now.
/// </summary>
public sealed class DayDelivery(DayPreparation preparation, DayPublishing publishing, IDayTracks tracks, IDayAssignments assignments, TimeProvider clock)
    : IProgramDelivery
{
    public async Task<Result<ProgramApplication>> DeliverAsync(
        ProgramTraining training, IReadOnlyList<ProgramDay> days, CancellationToken cancellationToken)
    {
        var prepared = await preparation.PrepareAsync(days, training.CourseId, cancellationToken);
        if (!prepared.IsSuccess) return prepared.Error;

        await tracks.HoldAsync(training.TenantId, training.Id, cancellationToken);
        var over = training.EndsAt <= CompanyAccess.EndedBy(clock.GetUtcNow());
        var outcomes = new List<DayOutcome>(days.Count);
        foreach (var (index, day) in prepared.Value.Index())
        {
            var published = await publishing.PublishAsync(training.TenantId, training.Id, day, over, cancellationToken);
            if (!published.IsSuccess) return published.Error;
            outcomes.Add(published.Value.Outcome);
            await tracks.PlaceAsync(training.TenantId, published.Value.TrackId, days[index], index + 1, cancellationToken);
        }

        await tracks.SetOpeningAsync(training.TenantId, training.Id, cancellationToken);
        await tracks.SaveAsync(cancellationToken);
        // people who joined after the training was first delivered get its days now
        await assignments.CatchUpAsync(training.TenantId, cancellationToken);
        return Result<ProgramApplication>.Success(new(
            outcomes.Count, Count(DayOutcome.Created), Count(DayOutcome.Updated), Count(DayOutcome.Kept), over));

        int Count(DayOutcome wanted) => outcomes.Count(outcome => outcome == wanted);
    }
}
