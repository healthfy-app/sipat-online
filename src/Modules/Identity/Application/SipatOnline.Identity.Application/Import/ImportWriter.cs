using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Participants;
using SipatOnline.Identity.Application.Passwords;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Import;

/// <summary>
/// Saves what a sheet planned in one transaction, with its line in the company's history and what follows from it: the
/// sectors of the units people are in, and the trainings of whoever arrived and of whoever moved. All of it, or nothing.
/// </summary>
public sealed class ImportWriter(
    IParticipantImportStore store,
    IPasswordRules passwords,
    UserJournal journal,
    IParticipantArrival arrival,
    IPlacementSync placement,
    TimeProvider clock)
{
    public async Task<Result<ImportResult>> SaveAsync(
        TenantId tenant,
        ImportCompany company,
        ImportPlan plan,
        ImportReport report,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<NewAccount> accounts = [];
        if (plan.Creates.Count > 0)
        {
            if (company.ParticipantRoleId is not { } role) return Result<ImportResult>.Failure(ImportErrors.Failed);
            // hashed before the transaction, all at once: one by one, the hashing alone makes a sheet of hundreds outlast the request
            var hashes = passwords.Hash(plan.Creates.Select(created => created.Password).ToArray());
            accounts = plan.Creates.Select((created, index) => new NewAccount(created.Account, hashes[index], role)).ToArray();
        }

        var resetHashes = passwords.Hash(plan.NewPasswords.Select(change => change.Password).ToArray());
        var resets = plan.NewPasswords.Select((change, index) => new PasswordReset(change.Person.Id, resetHashes[index])).ToArray();

        // the people, the sectors of their units and their trainings in one transaction: a delivery that fails takes the
        // sheet back too, so sending it again finds the same people still to create and gives them their days
        await using var transaction = await journal.BeginAsync(cancellationToken);
        // someone else may have taken the last places since they were counted
        if (await store.SeatsRefusalAsync(tenant, accounts.Count, company.Reach, cancellationToken) is { } full)
            return Result<ImportResult>.Failure(full);

        var changes = new ImportChanges(tenant, clock.GetUtcNow(), report.NewUnits, report.NewSectors, plan.Changed, resets, accounts);
        await journal.WriteAsync(UserAuditActions.Imported, Subject(report.Result), cancellationToken);
        // not a problem of any line (someone saved the same login at the same time): nothing of the sheet stays
        if (!await store.SaveAsync(changes, cancellationToken)) return Result<ImportResult>.Failure(ImportErrors.Failed);

        var moved = company.Moved();
        // a line with a unit and a sector makes that sector one of that unit
        await store.LinkPlacedAsync(tenant, cancellationToken);
        // people who arrive while a training is live start with its days already there
        if (accounts.Count > 0)
            await arrival.ArrivedAsync(tenant, accounts.Select(account => new UserId(account.Person.Id)).ToArray(), cancellationToken);
        if (moved.Count > 0) await placement.ChangedAsync(tenant, moved, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<ImportResult>.Success(report.Result);
    }

    /// <summary>The line in the history: how many it created and updated, and whose passwords it changed.</summary>
    private static string Subject(ImportResult result) =>
        $"created={result.Created};updated={result.Updated}" + (result.PasswordsChanged > 0 ? $";passwords={result.PasswordsChanged}" : "");
}
