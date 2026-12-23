using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Games;
using SipatOnline.Learning.Application.Programs;

namespace SipatOnline.Learning.Application.CompanyGames;

/// <summary>
/// The games a company may put in its trainings, on the plan that has quizzes: the operation's and its own. Its own are the
/// administration's to change; a coordinator changes the ones they made.
/// </summary>
public sealed class CompanyGameLibrary(CatalogAccess access, IProgramPlan plan, ICompanyReach reach, IGameReads games)
{
    public async Task<IReadOnlyList<LibraryGameModule>> ListAsync(CancellationToken cancellationToken)
    {
        if (access.CurrentCompanyId is not { } company || !await plan.HasGamesAsync(cancellationToken)) return [];
        var all = (await reach.CurrentAsync(cancellationToken)).WholeCompany;
        return [.. (await games.ListAsync(cancellationToken))
            .Where(item => item.Module.IsFor(company))
            .Select(item => item with { CanChange = all || item.Module.IsBy(access.AuthorId) })];
    }
}
