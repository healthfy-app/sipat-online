using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Domain.Plans;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.CompanyTrainings;
using SipatOnline.Learning.Application.Games;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.CompanyGames;

/// <summary>
/// The door to the company's own games, on the plan that has quizzes. One to be changed has to be the company's: the
/// operation's are used as they are (a copy can be changed). A coordinator changes only the ones they made, while those
/// are in no training that also reaches others. On success the request may make games of its company, or change that one game.
/// </summary>
public sealed class CompanyGameDoor(
    CatalogAccess access, ICompanyPlans plans, ICompanyReach reach, IGameReads games, ICompanyTrainings trainings, CatalogAccessGrant grant)
{
    /// <summary>To make games: says of which company they are.</summary>
    public async Task<Result<Guid>> EnterToMakeAsync(CancellationToken cancellationToken)
    {
        var company = await CompanyAsync(cancellationToken);
        if (company.IsSuccess) grant.Grant(CatalogPermission.MakeGames, company.Value);
        return company;
    }

    /// <summary>To change or delete this game.</summary>
    public async Task<Result<GameModule>> EnterToChangeAsync(Guid moduleId, CancellationToken cancellationToken)
    {
        var company = await CompanyAsync(cancellationToken);
        if (!company.IsSuccess) return company.Error;
        if (await games.FindAsync(moduleId, cancellationToken) is not { } game || !game.IsFor(company.Value)) return CompanyGameErrors.NotFound;
        if (game.TenantId is null) return CompanyGameErrors.OfTheOperation;
        if (!(await reach.CurrentAsync(cancellationToken)).WholeCompany)
        {
            if (!game.IsBy(access.AuthorId)) return CompanyGameErrors.OfTheCompany;
            if (await trainings.HasGameInOthersAsync(company.Value, moduleId, cancellationToken)) return CompanyGameErrors.InOthersTraining;
        }

        grant.Grant(CatalogPermission.ChangeGame, moduleId);
        return Result<GameModule>.Success(game);
    }

    private async Task<Result<Guid>> CompanyAsync(CancellationToken cancellationToken)
    {
        if (access.CurrentCompanyId is not { } company || company == Guid.Empty) return LearningErrors.TenantRequired;
        return (await plans.CapabilitiesAsync(cancellationToken)).Quizzes ? Result<Guid>.Success(company) : PlanRefusal.Of(PlanFeature.Games);
    }
}
