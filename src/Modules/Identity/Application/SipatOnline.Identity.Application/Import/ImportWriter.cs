using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Application.Participants;
using SipatOnline.Identity.Application.Passwords;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Import;

namespace SipatOnline.Identity.Application.Import;

/// <summary>
/// Saves what a sheet planned in one transaction, with its line in the company's history and what follows from it: the
/// sectors of the units people are in, and the trainings of whoever arrived and of whoever moved. All of it, or nothing.
/// </summary>
public sealed class ImportWriter(
    IParticipantImportStore store,
    IPasswordRules passwords,
    AuditedChange audited,
    AuditLines lines,
    IParticipantArrival arrival,
    IPlacementSync placement)
{
    public async Task<Result<ImportResult>> SaveAsync(ImportCompany company, ImportPlan plan, ImportReport report, CancellationToken cancellationToken)
    {
        if (Changes(company, plan, report) is not { } changes) return ImportErrors.Failed;
        // a delivery that fails takes the sheet back too, so sending it again finds the same people still to create and
        // gives them their days
        return await audited.RunAsync(
            token => ApplyAsync(company, changes, report.Result, token),
            saved => lines.Accounts(company.Tenant, UserAuditActions.Imported, Subject(saved)),
            cancellationToken);
    }

    /// <summary>Everything the sheet changes, or null when it creates people and the platform has no role to give them.</summary>
    private ImportChanges? Changes(ImportCompany company, ImportPlan plan, ImportReport report)
    {
        IReadOnlyList<NewAccount> accounts = [];
        if (plan.Creates.Count > 0)
        {
            if (company.ParticipantRoleId is not { } role) return null;
            // hashed before the transaction, all at once: one by one, the hashing alone makes a sheet of hundreds outlast the request
            var hashes = passwords.Hash(plan.Creates.Select(created => created.Password).ToArray());
            accounts = plan.Creates.Select((created, index) => new NewAccount(created.Person, hashes[index], role)).ToArray();
        }

        var resetHashes = passwords.Hash(plan.NewPasswords.Select(change => change.Password).ToArray());
        var resets = plan.NewPasswords.Select((change, index) => new ImportedPassword(change.Person.Id, change.Person.Version, resetHashes[index])).ToArray();
        return new ImportChanges(company.Tenant, report.NewUnits, report.NewSectors, plan.Changed, resets, accounts);
    }

    private async Task<Result<ImportResult>> ApplyAsync(ImportCompany company, ImportChanges changes, ImportResult result, CancellationToken cancellationToken)
    {
        // someone else may have taken the last places since they were counted
        if (await store.SeatsRefusalAsync(company.Tenant, changes.Accounts.Count, company.Reach, cancellationToken) is { } full) return full;
        // not a problem of any line (someone saved the same login at the same time): nothing of the sheet stays
        if (!await store.SaveAsync(changes, cancellationToken)) return ImportErrors.Failed;

        // people who arrive while a training is live start with its days already there
        if (changes.Accounts.Count > 0)
            await arrival.ArrivedAsync(company.Tenant, changes.Accounts.Select(account => account.Person.Account.Id).ToArray(), cancellationToken);
        if (company.Moved() is { Count: > 0 } moved) await placement.ChangedAsync(company.Tenant, moved, cancellationToken);
        return Result<ImportResult>.Success(result);
    }

    /// <summary>The line in the history: how many it created and updated, and whose passwords it changed.</summary>
    private static string Subject(ImportResult result) =>
        $"created={result.Created};updated={result.Updated}" + (result.PasswordsChanged > 0 ? $";passwords={result.PasswordsChanged}" : "");
}
