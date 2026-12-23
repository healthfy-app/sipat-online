using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Games;
using SipatOnline.Learning.Application.Programs;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>
/// The catalog the company's plan allows: the operation's published assuntos it can use (with videos), the library's
/// videos but the ones it cannot use (<see cref="BlockedVideos"/>, the same rule the days follow), and, on the plan with
/// quizzes, the operation's games and its own. Each part is read already filtered.
/// </summary>
public sealed class GetCompanyCatalog(IProgramPlan plan, BlockedVideos blocked, ICompanyCatalogReads reads, IGameModuleStore modules, ITenantContext tenant)
    : IUseCase<CompanyCatalogQuery, CompanyCatalog>
{
    public async Task<Result<CompanyCatalog>> HandleAsync(CompanyCatalogQuery query, CancellationToken cancellationToken)
    {
        var hidden = await plan.HiddenSubjectsAsync(cancellationToken);
        // an assunto with no video the company sees has nothing to offer
        var themes = (await reads.PublishedSubjectsAsync(hidden, cancellationToken)).Where(course => course.Videos.Count > 0).ToArray();
        var videos = await reads.LibraryAsync(await blocked.ListAsync(cancellationToken), cancellationToken);
        var company = tenant.CurrentTenantId?.Value;
        // the operation's games and the company's own, never another company's
        IReadOnlyList<LibraryGameModule> games = await plan.HasGamesAsync(cancellationToken)
            ? (await modules.ListAsync(cancellationToken)).Where(item => item.Module.TenantId is null || item.Module.TenantId == company).ToArray()
            : [];
        return Result<CompanyCatalog>.Success(new CompanyCatalog(themes, videos, games));
    }
}
