using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Application.Registry;
using SipatOnline.Identity.Domain.Import;

namespace SipatOnline.Identity.Application.Import;

/// <summary>
/// The HR sheet of participants: each line updates the participant it names (by login, or registration when there is no
/// login) or creates a new one. A blank cell never erases what is there, the login of whoever exists never changes, the
/// password of the sheet becomes the password of a collaborator who already exists (how a load sent with the wrong
/// passwords is put right; never an administrator's, a coordinator's or one's own), the e-mail of another administrator
/// stays, and nobody out of reach of who imports, or above them, is touched. The preview runs the same rules and saves nothing; each save is one transaction
/// (the front sends a big sheet in chunks of 100 lines, to fit the request timeout).
/// </summary>
public sealed class ImportParticipants(
    CompanyPeopleAccess people,
    ICompanyPlaces places,
    IParticipantImportStore store,
    ImportPlanner planner,
    ImportWriter writer) : IUseCase<ImportParticipantsCommand, ImportResult>
{
    public const int MaximumRows = 2000;

    public async Task<Result<ImportResult>> HandleAsync(ImportParticipantsCommand command, CancellationToken cancellationToken)
    {
        var manager = await people.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<ImportResult>.Failure(manager.Error);
        var (tenant, reach, me) = manager.Value;
        var rows = command.Rows ?? [];
        if (rows.Count > MaximumRows) return Result<ImportResult>.Failure(ImportErrors.TooManyRows);

        // a coordinator of one unit has nothing to choose: whoever comes without a unit goes into it
        var defaultUnit = command.DefaultUnitId ?? (reach.Units is { Count: 1 } only ? only.Single() : null);
        if (defaultUnit is { } chosen && (!reach.Covers(chosen) || !await places.UnitListedAsync(tenant, chosen, cancellationToken)))
            return Result<ImportResult>.Failure(reach.WholeCompany ? ImportErrors.UnitNotListed : ImportErrors.NotYourUnit);

        var roster = await store.LoadAsync(tenant, reach, cancellationToken);
        var company = new ImportCompany(tenant, roster, reach, me, defaultUnit);
        var plan = await planner.PlanAsync(rows, company, command.CreateOnly);
        var report = ImportReport.Of(plan, company);
        return command.DryRun
            ? Result<ImportResult>.Success(report.Result)
            : await writer.SaveAsync(company, plan, report, cancellationToken);
    }
}
