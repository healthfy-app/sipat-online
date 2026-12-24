using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.CompanyGames;
using SipatOnline.Learning.Application.Programs;

namespace SipatOnline.Learning.Application.Catalog.Offered;

/// <summary>
/// The catalog the company's plan allows: the operation's published assuntos it can use (with videos), the library's
/// videos but the ones it cannot use (<see cref="BlockedVideos"/>, the same rule the days follow), and, on the plan with
/// quizzes, the operation's games and its own. Each part is read already filtered.
/// </summary>
public sealed class GetCompanyCatalog(
    IProgramPlan plan, BlockedVideos blocked, ICompanyCatalogReads reads, CompanyGameLibrary games, CatalogLabelReading labels)
    : IUseCase<CompanyCatalogQuery, CompanyCatalog>
{
    public async Task<Result<CompanyCatalog>> HandleAsync(CompanyCatalogQuery query, CancellationToken cancellationToken)
    {
        var hidden = await plan.HiddenSubjectsAsync(cancellationToken);
        // an assunto with no video the company sees has nothing to offer
        var themes = (await reads.PublishedSubjectsAsync(hidden, cancellationToken)).Where(course => course.Videos.Count > 0).ToArray();
        var videos = await reads.LibraryAsync(await blocked.ListAsync(cancellationToken), cancellationToken);
        return Result<CompanyCatalog>.Success(new CompanyCatalog(
            themes, videos, await games.ListAsync(cancellationToken), await labels.ReadAsync([.. videos.Select(video => video.Video.Id)], cancellationToken)));
    }
}
