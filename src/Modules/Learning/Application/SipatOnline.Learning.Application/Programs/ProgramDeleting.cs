using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Contracts;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>
/// Deletes a training: the training, its content and the days it had delivered go. One that a participant has started,
/// or that is over, has to be ended first; deleting it then takes the participants' progress and game results with it.
/// What the other modules keep about it goes too. The certificates are never deleted: each one keeps its own copy of the
/// training and stays with the person.
/// </summary>
public sealed class ProgramDeleting(
    ProgramAccess access,
    IProgramTrainings trainings,
    IEnumerable<ITrainingTraces> traces,
    ProgramChange change,
    TimeProvider clock)
{
    public async Task<Result<Done>> DeleteAsync(Guid sipatId, bool justCreated, CancellationToken cancellationToken)
    {
        var found = await FindAsync(sipatId, justCreated, cancellationToken);
        if (!found.IsSuccess) return found.Error;
        var deleted = await change.OnTrainingAsync(found.Value,
            async token =>
            {
                // found again now that nobody else changes it: whoever was changing it may have deleted it, or put it out
                var held = await FindAsync(sipatId, justCreated, token);
                if (!held.IsSuccess) return held.Error;
                var sipat = held.Value;
                if (await RefuseAsync(sipat, token) is { } refused) return refused;
                foreach (var kept in traces) await kept.EraseAsync(sipat.TenantId, sipatId, token);
                await trainings.DeleteAsync(sipat, token);
                return Done.Success;
            },
            _ => new ProgramAct("sipat.deleted"), cancellationToken);
        return deleted.AsDone();
    }

    private Task<Result<ProgramTraining>> FindAsync(Guid sipatId, bool justCreated, CancellationToken cancellationToken) =>
        justCreated ? access.FindJustCreatedAsync(sipatId, cancellationToken) : access.FindAsync(sipatId, changes: true, cancellationToken);

    /// <summary>Why it cannot be deleted before it is ended, or null: it is over, or somebody has started it.</summary>
    private async Task<DomainError?> RefuseAsync(ProgramTraining sipat, CancellationToken cancellationToken)
    {
        // of one already ended too: it takes with it what people did, and nobody does anything more meanwhile
        var use = await trainings.HoldUseAsync(sipat.Id, cancellationToken);
        if (sipat.Cancelled) return null;
        if (use.Delivered && sipat.Published && sipat.EndsAt <= clock.GetUtcNow()) return ProgramErrors.Finished;
        return use.Started ? ProgramErrors.Started : null;
    }
}
