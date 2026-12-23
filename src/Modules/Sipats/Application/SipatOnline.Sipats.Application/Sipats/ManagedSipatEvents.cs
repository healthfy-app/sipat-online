using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Contracts;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Sipats.Application.Sipats;

/// <summary>
/// The trainings whoever asks manages: finding one they see, and changing one that is theirs to change, saved with its
/// record in the audit. Every use case that opens or changes a single training goes through here.
/// </summary>
public sealed class ManagedSipatEvents(SipatEventAccess access, ISipatEventStore store, SipatEventJournal journal, ITrainingWindow window)
{
    /// <summary>The training, when whoever asks manages trainings and sees it.</summary>
    public Task<Result<SipatEvent>> FindAsync(Guid id, CancellationToken cancellationToken) => FindAsync(id, hold: false, cancellationToken);

    /// <summary>
    /// Applies the change to the training when it is theirs to change, and saves it with the audit's <paramref name="action"/>.
    /// The training is held meanwhile: two people changing it at the same moment go one after the other, each over what the
    /// other left.
    /// </summary>
    public async Task<Result<SipatEvent>> ChangeAsync(
        Guid id,
        string action,
        Func<SipatEvent, Result<SipatEvent>> change,
        CancellationToken cancellationToken)
    {
        var actor = access.Actor();
        if (!actor.IsSuccess) return actor.Error;
        return await journal.SaveAsync(actor.Value, action, token => ApplyAsync(id, change, token), cancellationToken);
    }

    private async Task<Result<SipatEvent>> ApplyAsync(
        Guid id, Func<SipatEvent, Result<SipatEvent>> change, CancellationToken cancellationToken)
    {
        var found = await FindAsync(id, hold: true, cancellationToken);
        if (!found.IsSuccess) return found;

        var owned = await store.CheckOwnedAsync(access.Company().Value, id, cancellationToken);
        if (!owned.IsSuccess) return owned.Error;

        // one that ended stays as it was
        if (await window.RefuseFrozenAsync(found.Value.EndsAt, cancellationToken) is { } ended) return ended;

        var (endsBefore, liveBefore) = (found.Value.EndsAt, found.Value.Status == SipatEventStatus.Published);
        var changed = change(found.Value);
        if (!changed.IsSuccess) return changed;

        // a new end, or going out, ends by the company's last day; cancelling or bringing back one still running does not ask
        var goesLive = !liveBefore && changed.Value.Status == SipatEventStatus.Published;
        if ((changed.Value.EndsAt != endsBefore || goesLive) && await window.RefuseEndAsync(changed.Value.EndsAt, cancellationToken) is { } late)
            return late;

        await store.SaveAsync(changed.Value, cancellationToken);
        return changed;
    }

    private async Task<Result<SipatEvent>> FindAsync(Guid id, bool hold, CancellationToken cancellationToken)
    {
        var manages = await access.ManagesAsync(cancellationToken);
        if (!manages.IsSuccess) return manages.Error;

        var company = access.Company();
        if (!company.IsSuccess) return company.Error;

        if (hold) await store.HoldAsync(id, cancellationToken);
        return await store.FindAsync(id, cancellationToken) is { } training
            ? Result<SipatEvent>.Success(training)
            : Result<SipatEvent>.Failure(SipatsErrors.NotFound);
    }
}
