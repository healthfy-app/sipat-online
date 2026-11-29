using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SipatOnline.Infrastructure.Chat;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Infrastructure.Comments;

/// <summary>A company in the operation's view of the likes, with how many likes its people gave.</summary>
public sealed record VideoLikeCompany(Guid Id, string Name, int Likes);

/// <summary>Something written under a video, as the operation reads it beside the likes.</summary>
public sealed record VideoLikeWords(string Author, string Company, string Body, DateTimeOffset SentAt);

/// <summary>
/// A video in the operation's view: how many liked it, how many watched it (the likes over them is how much it was
/// liked), how many comments it has, the companies that liked it the most and the last things said under it.
/// </summary>
public sealed record VideoLikeRow(string Reference, string Title, string? Picture, string Provider, int Likes, int Viewers, int Comments,
    DateTimeOffset LastLikedAt, IReadOnlyList<VideoLikeCompany> Companies, IReadOnlyList<VideoLikeWords> Said);

/// <summary>The totals on top of the operation's view, the companies to filter by, and the videos, the most liked first.</summary>
public sealed record VideoLikeReport(int Likes, int Videos, int People, int Comments, IReadOnlyList<VideoLikeCompany> Companies,
    IReadOnlyList<VideoLikeRow> Rows);

/// <summary>
/// What the operation sees of the likes in every company: which videos people like, how much, where, and what they said.
/// The likes of a video are counted per video, whatever training or company it is in.
/// </summary>
public sealed class VideoLikeReportService(PlatformDbContext db, IMemoryCache cache)
{
    private const int RowLimit = 200;
    private const int CompaniesPerVideo = 5;
    private const int WordsPerVideo = 3;
    private static readonly TimeSpan Kept = TimeSpan.FromSeconds(30);

    public Task<VideoLikeReport> ReportAsync(Guid? companyId, CancellationToken token) =>
        cache.GetOrCreateAsync($"video-like-report:{companyId:N}", entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = Kept;
            return LoadAsync(companyId, token);
        })!;

    private async Task<VideoLikeReport> LoadAsync(Guid? companyId, CancellationToken token)
    {
        var names = await db.Tenants.AsNoTracking().Select(company => new { company.Id, company.Name }).ToDictionaryAsync(item => item.Id, item => item.Name, token);
        var allLikes = db.VideoLikes.AsNoTracking();
        // the companies with likes, for the filter: always all of them
        var byCompany = await allLikes.GroupBy(item => item.TenantId).Select(group => new { group.Key, Likes = group.Count() }).ToListAsync(token);
        var companies = byCompany.Select(item => new VideoLikeCompany(item.Key, names.GetValueOrDefault(item.Key) ?? "Empresa removida", item.Likes))
            .OrderByDescending(item => item.Likes).ThenBy(item => item.Name).ToArray();

        var likes = companyId is { } only ? allLikes.Where(item => item.TenantId == only) : allLikes;
        var perVideo = await likes.GroupBy(item => item.VideoReference)
            .Select(group => new { Reference = group.Key, Likes = group.Count(), Last = group.Max(item => item.LikedAt) })
            .OrderByDescending(item => item.Likes).ThenByDescending(item => item.Last).Take(RowLimit).ToListAsync(token);
        var total = await likes.CountAsync(token);
        var people = await likes.Select(item => item.UserId).Distinct().CountAsync(token);
        var comments = db.VideoComments.AsNoTracking().Where(item => item.ParentId == null && item.RemovedAt == null && item.HiddenAt == null &&
            (companyId == null || item.TenantId == companyId));
        var commentTotal = await comments.CountAsync(token);
        if (perVideo.Count == 0) return new VideoLikeReport(total, 0, people, commentTotal, companies, []);

        var references = perVideo.Select(item => item.Reference).ToArray();
        var videoCompanies = (await likes.Where(item => references.Contains(item.VideoReference))
                .GroupBy(item => new { item.VideoReference, item.TenantId })
                .Select(group => new { group.Key.VideoReference, group.Key.TenantId, Likes = group.Count() }).ToListAsync(token))
            .ToLookup(item => item.VideoReference);
        // who watched it: anyone with progress on a lesson of the video
        var lessons = db.LearningLessons.AsNoTracking().Where(lesson => references.Contains(lesson.ProviderAssetReference) &&
            (companyId == null || lesson.TenantId == companyId));
        var viewers = await (from progress in db.LearningProgress.AsNoTracking()
                             join lesson in lessons on progress.LessonId equals lesson.Id
                             group progress.ParticipantId by lesson.ProviderAssetReference into watched
                             select new { Reference = watched.Key, People = watched.Distinct().Count() })
            .ToDictionaryAsync(item => item.Reference, item => item.People, token);
        var titles = await lessons.GroupBy(lesson => lesson.ProviderAssetReference)
            .Select(group => new { group.Key, Title = group.Max(lesson => lesson.Title) }).ToDictionaryAsync(item => item.Key, item => item.Title, token);
        var commentCounts = await comments.Where(item => references.Contains(item.VideoReference)).GroupBy(item => item.VideoReference)
            .Select(group => new { group.Key, Count = group.Count() }).ToDictionaryAsync(item => item.Key, item => item.Count, token);
        var catalogIds = references.Select(CatalogId).OfType<Guid>().ToArray();
        var library = await db.PlatformCourseVideos.AsNoTracking().Where(video => catalogIds.Contains(video.Id))
            .Select(video => new { video.Id, video.Title, video.ThumbnailUpdatedAt, HasPicture = video.ThumbnailContentType != null })
            .ToDictionaryAsync(item => item.Id, token);
        var said = (await comments.Where(item => references.Contains(item.VideoReference)).OrderByDescending(item => item.Id).Take(RowLimit * WordsPerVideo)
                .Select(item => new { item.VideoReference, item.TenantId, item.AuthorId, item.FromOperation, item.Body, item.SentAt }).ToListAsync(token))
            .GroupBy(item => item.VideoReference).ToDictionary(group => group.Key, group => group.Take(WordsPerVideo).ToArray());
        var authorIds = said.Values.SelectMany(items => items).Select(item => item.AuthorId).Distinct().ToArray();
        var authors = await db.Users.AsNoTracking().Where(user => authorIds.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, user => user.DisplayName, token);

        var rows = perVideo.Select(item =>
        {
            var external = LessonReference.TryParseExternal(item.Reference, out var provider, out var externalId);
            var video = CatalogId(item.Reference) is Guid id ? library.GetValueOrDefault(id) : null;
            var picture = external && provider == VideoProvider.YouTube ? $"https://i.ytimg.com/vi/{externalId}/hqdefault.jpg"
                : video is { HasPicture: true } ? $"/api/platform/catalog/videos/{video.Id:D}/thumbnail?v={video.ThumbnailUpdatedAt?.ToUnixTimeMilliseconds()}"
                : null;
            return new VideoLikeRow(
                item.Reference,
                video?.Title ?? titles.GetValueOrDefault(item.Reference) ?? "Vídeo removido",
                picture,
                provider.ToString(),
                item.Likes,
                Math.Max(viewers.GetValueOrDefault(item.Reference), item.Likes),
                commentCounts.GetValueOrDefault(item.Reference),
                item.Last,
                videoCompanies[item.Reference].OrderByDescending(company => company.Likes).Take(CompaniesPerVideo)
                    .Select(company => new VideoLikeCompany(company.TenantId, names.GetValueOrDefault(company.TenantId) ?? "Empresa removida", company.Likes)).ToArray(),
                (said.GetValueOrDefault(item.Reference) ?? []).Select(words => new VideoLikeWords(
                    words.FromOperation ? ChatService.OperationName : authors.GetValueOrDefault(words.AuthorId) ?? "Pessoa removida",
                    names.GetValueOrDefault(words.TenantId) ?? "Empresa removida", words.Body, words.SentAt)).ToArray());
        }).ToArray();
        return new VideoLikeReport(total, rows.Length, people, commentTotal, companies, rows);
    }

    private static Guid? CatalogId(string reference) =>
        reference.StartsWith("catalog:", StringComparison.Ordinal) && Guid.TryParse(reference["catalog:".Length..], out var id) ? id : null;
}
