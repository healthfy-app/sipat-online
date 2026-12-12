using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Application.Signup.Desk;

namespace SipatOnline.Identity.Application.Signup.Roster;

/// <summary>Adds a sheet to the HR list (<see cref="SignupRosterMerge"/>), or only says what it would do.</summary>
public sealed class AddSignupRoster(CompanyPeopleAccess people, ISignupRosterStore store, SignupDeskHistory history, TimeProvider clock)
    : IUseCase<AddSignupRosterCommand, SignupRosterResult>
{
    public async Task<Result<SignupRosterResult>> HandleAsync(AddSignupRosterCommand command, CancellationToken cancellationToken)
    {
        var administrator = await people.AdministratorAsync(cancellationToken);
        if (!administrator.IsSuccess) return Result<SignupRosterResult>.Failure(administrator.Error);
        var tenant = administrator.Value.Tenant.Value;
        var rows = command.Rows ?? [];
        if (rows.Count > SignupRosterErrors.MaximumRows) return Result<SignupRosterResult>.Failure(SignupRosterErrors.TooMany);

        var merged = SignupRosterMerge.Merge(await store.BookAsync(tenant, cancellationToken), rows);
        if (!merged.IsSuccess) return Result<SignupRosterResult>.Failure(merged.Error);
        var (result, changed, added) = merged.Value;
        if (command.DryRun || result.Added + result.Updated + result.AlreadyIn == 0) return Result<SignupRosterResult>.Success(result);

        store.Stage(tenant, changed, added, clock.GetUtcNow());
        await history.RosterAsync("signup.roster.changed", $"added={result.Added};updated={result.Updated}", cancellationToken);
        // someone else was saving the list: nothing of this one stays
        return await store.SaveAsync(cancellationToken) ? Result<SignupRosterResult>.Success(result) : Result<SignupRosterResult>.Failure(SignupRosterErrors.Failed);
    }
}
