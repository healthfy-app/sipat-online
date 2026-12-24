using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Domain.Signup.Roster;

namespace SipatOnline.Identity.Application.Signup.Roster;

/// <summary>Adds a sheet to the HR list (<see cref="SignupRosterMerge"/>), or only says what it would do.</summary>
public sealed class AddSignupRoster(CompanyPeopleAccess people, ISignupRosterStore store, AuditedChange audited, AuditLines lines, TimeProvider clock)
    : IUseCase<AddSignupRosterCommand, SignupRosterResult>
{
    public async Task<Result<SignupRosterResult>> HandleAsync(AddSignupRosterCommand command, CancellationToken cancellationToken)
    {
        var administrator = await people.AdministratorAsync(cancellationToken);
        if (!administrator.IsSuccess) return administrator.Error;
        var tenant = administrator.Value.Tenant;
        var rows = command.Rows ?? [];
        if (rows.Count > SignupRosterErrors.MaximumRows) return SignupRosterErrors.TooMany;
        var merged = SignupRosterMerge.Merge(await store.BookAsync(tenant, cancellationToken), rows);
        if (!merged.IsSuccess) return merged.Error;
        var result = merged.Value.Result;
        if (command.DryRun || result.Added + result.Updated + result.AlreadyIn == 0) return Result<SignupRosterResult>.Success(result);

        var saved = await audited.RunAsync(
            // someone else was saving the list: nothing of this one stays
            async token => await store.ApplyAsync(tenant, merged.Value, clock.GetUtcNow(), token) ? Done.Success : SignupRosterErrors.Failed,
            _ => lines.SignupRoster(SignupAuditActions.RosterChanged, $"added={result.Added};updated={result.Updated}"),
            cancellationToken);
        return saved.Map(_ => result);
    }
}
