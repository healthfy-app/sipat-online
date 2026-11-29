using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SipatOnline.Infrastructure.Chat;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Infrastructure.Comments;

/// <summary>A company in the operation's view of the likes, with how many likes its people gave.</summary>
public sealed record VideoLikeCompany(Guid Id, string Name, int Likes);

/// <summary>Words about a video, as the operation reads them: a comment under the video or the feedback of a like.</summary>
public sealed record VideoLikeWords(string Author, string Company, string Body, DateTimeOffset SentAt, string? Video = null, int Likes = 0);

/// <summary>How many likes came on one day (the day as it is in Brazil).</summary>
public sealed record VideoLikeDay(DateOnly Day, int Likes);

/// <summary>
/// A video in the operation's view. <paramref name="Likes"/>: in the period; <paramref name="Rate"/>: the part of who
/// ever watched it that liked it (all the time, whatever the period). <paramref name="Comments"/> are the comments
/// under the video; <paramref name="Feedbacks"/>, the feedbacks of the likes (the box after liking).
/// </summary>
public sealed record VideoLikeRow(string Reference, string Title, string? Picture, string? Frame, string Provider, int Likes, int Viewers, int Rate,
    int Comments, int Feedbacks, DateTimeOffset LastLikedAt, IReadOnlyList<VideoLikeCompany> Companies);

/// <summary>A comment under a video with every answer it got, the oldest answer first.</summary>
public sealed record VideoLikeThread(string Author, string Company, string Body, DateTimeOffset SentAt, IReadOnlyList<VideoLikeWords> Replies, int Likes = 0);

/// <summary>Everything said about one video: every feedback of its likes and every comment under it, with the conversations.</summary>
public sealed record VideoLikeConversation(IReadOnlyList<VideoLikeWords> Feedback, IReadOnlyList<VideoLikeThread> Comments);

/// <summary>A video many watched and few liked: worth a look.</summary>
public sealed record VideoLikeAttention(string Reference, string Title, string? Picture, string? Frame, int Viewers, int Likes, int Rate);

/// <summary>
/// The operation's view of the likes. <paramref name="PreviousLikes"/> is the period before, of the same length (null
/// for all the time); <paramref name="Rate"/> is how much of who watched liked, over every watched video.
/// </summary>
public sealed record VideoLikeReport(int Likes, int? PreviousLikes, int Videos, int People, int Comments, int Replies, int CommentLikes, int Feedbacks, int Rate,
    IReadOnlyList<VideoLikeDay> Days, IReadOnlyList<VideoLikeCompany> Companies, IReadOnlyList<VideoLikeRow> Rows,
    IReadOnlyList<VideoLikeAttention> Attention, IReadOnlyList<VideoLikeWords> LatestFeedback, IReadOnlyList<VideoLikeTopComment> TopComments);

/// <summary>A comment (or an answer, <paramref name="Answer"/>) among the most liked, with the video it is under.</summary>
public sealed record VideoLikeTopComment(string Author, string Company, string Body, DateTimeOffset SentAt, int Likes, bool Answer, string Video,
    string? Picture, string? Frame);

/// <summary>
/// What the operation sees of the likes in every company: which videos people like, how much, where, the feedbacks
/// of the likes and the comments under the videos. The likes of a video are counted per video, whatever training it is in.
/// </summary>
public sealed class VideoLikeReportService(PlatformDbContext db, IMemoryCache cache, TimeProvider clock)
{
    private const int RowLimit = 200;
    private const int CompaniesPerVideo = 5;
    /// <summary>A video with more than this many comments or feedbacks shows the newest ones.</summary>
    private const int ConversationLimit = 500;
    private const int LatestFeedbackCount = 8;
    private const int AttentionCount = 5;
    private const int TopCommentCount = 10;
    /// <summary>Fewer people than this watching says too little about a video.</summary>
    private const int AttentionMinimumViewers = 5;
    /// <summary>The chart of "all the time" shows at most this many days.</summary>
    private const int ChartDays = 90;
    private static readonly TimeSpan Kept = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan Brazil = TimeSpan.FromHours(-3);

    public Task<VideoLikeReport> ReportAsync(Guid? companyId, int? days, CancellationToken token)
    {
        var period = days is > 0 and <= 366 ? days : null;
        return cache.GetOrCreateAsync($"video-like-report:{companyId:N}:{period}", entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = Kept;
            return LoadAsync(companyId, period, token);
        })!;
    }

    private async Task<VideoLikeReport> LoadAsync(Guid? companyId, int? days, CancellationToken token)
    {
        var now = clock.GetUtcNow();
        var today = DateOnly.FromDateTime(now.ToOffset(Brazil).DateTime);
        // the period starts at the beginning of a day in Brazil, so the chart and the totals agree
        DateTimeOffset? since = days is { } length ? new DateTimeOffset(today.AddDays(1 - length).ToDateTime(TimeOnly.MinValue), Brazil).ToUniversalTime() : null;
        var names = await db.Tenants.AsNoTracking().Select(company => new { company.Id, company.Name }).ToDictionaryAsync(item => item.Id, item => item.Name, token);
        var allLikes = db.VideoLikes.AsNoTracking();
        // the companies with likes, for the filter: always all of them
        var byCompany = await allLikes.GroupBy(item => item.TenantId).Select(group => new { group.Key, Likes = group.Count() }).ToListAsync(token);
        var companies = byCompany.Select(item => new VideoLikeCompany(item.Key, names.GetValueOrDefault(item.Key) ?? "Empresa removida", item.Likes))
            .OrderByDescending(item => item.Likes).ThenBy(item => item.Name).ToArray();

        var everLiked = companyId is { } only ? allLikes.Where(item => item.TenantId == only) : allLikes;
        var likes = since is { } start ? everLiked.Where(item => item.LikedAt >= start) : everLiked;
        int? previous = since is { } from && days is { } span
            ? await everLiked.CountAsync(item => item.LikedAt >= from.AddDays(-span) && item.LikedAt < from, token)
            : null;
        var total = await likes.CountAsync(token);
        var people = await likes.Select(item => item.UserId).Distinct().CountAsync(token);
        var comments = db.VideoComments.AsNoTracking().Where(item => item.ParentId == null && item.RemovedAt == null && item.HiddenAt == null &&
            (companyId == null || item.TenantId == companyId) && (since == null || item.SentAt >= since));
        var commentTotal = await comments.CountAsync(token);
        // the answers to them, in the same period, while the comment they answer is still there
        var replyTotal = await db.VideoComments.AsNoTracking().Where(item => item.ParentId != null && item.RemovedAt == null && item.HiddenAt == null &&
            (companyId == null || item.TenantId == companyId) && (since == null || item.SentAt >= since) &&
            db.VideoComments.Any(parent => parent.Id == item.ParentId && parent.RemovedAt == null && parent.HiddenAt == null)).CountAsync(token);
        // the likes the comments under the videos got, in the period: a comment liked is one that people agree with
        var commentLikes = await db.CommentLikes.AsNoTracking().Where(like => (companyId == null || like.TenantId == companyId) && (since == null || like.LikedAt >= since) &&
            db.VideoComments.Any(comment => comment.Id == like.CommentId && comment.RemovedAt == null && comment.HiddenAt == null &&
                (comment.ParentId == null || db.VideoComments.Any(parent => parent.Id == comment.ParentId && parent.RemovedAt == null && parent.HiddenAt == null)))).CountAsync(token);
        var feedbacks = likes.Where(item => item.Comment != null);
        var feedbackTotal = await feedbacks.CountAsync(token);
        var series = await DaysAsync(likes, today, days, token);

        // who watched each video, all the time: anyone with progress on a lesson of it
        var watched = await (from progress in db.LearningProgress.AsNoTracking()
                             join lesson in db.LearningLessons.AsNoTracking() on progress.LessonId equals lesson.Id
                             where companyId == null || lesson.TenantId == companyId
                             group progress.ParticipantId by lesson.ProviderAssetReference into watchers
                             select new { Reference = watchers.Key, People = watchers.Distinct().Count() })
            .ToDictionaryAsync(item => item.Reference, item => item.People, token);
        var likedEver = await everLiked.GroupBy(item => item.VideoReference).Select(group => new { group.Key, Likes = group.Count() })
            .ToDictionaryAsync(item => item.Key, item => item.Likes, token);
        int RateOf(string reference)
        {
            var liked = likedEver.GetValueOrDefault(reference);
            var viewers = Math.Max(watched.GetValueOrDefault(reference), liked);
            return viewers == 0 ? 0 : (int)Math.Round(liked * 100.0 / viewers);
        }
        var watchedPeople = watched.Keys.Concat(likedEver.Keys).Distinct().Sum(reference => Math.Max(watched.GetValueOrDefault(reference), likedEver.GetValueOrDefault(reference)));
        var rate = watchedPeople == 0 ? 0 : (int)Math.Round(likedEver.Values.Sum() * 100.0 / watchedPeople);

        var perVideo = await likes.GroupBy(item => item.VideoReference)
            .Select(group => new { Reference = group.Key, Likes = group.Count(), Feedbacks = group.Count(item => item.Comment != null), Last = group.Max(item => item.LikedAt) })
            .OrderByDescending(item => item.Likes).ThenByDescending(item => item.Last).Take(RowLimit).ToListAsync(token);
        var attentionReferences = watched.Where(item => item.Value >= AttentionMinimumViewers)
            .Select(item => (Reference: item.Key, Viewers: item.Value, Rate: RateOf(item.Key)))
            .OrderBy(item => item.Rate).ThenByDescending(item => item.Viewers).Take(AttentionCount).ToArray();

        // the comments (and answers) under the videos that got the most likes in the period
        var topLiked = await db.CommentLikes.AsNoTracking()
            .Where(like => (companyId == null || like.TenantId == companyId) && (since == null || like.LikedAt >= since))
            .GroupBy(like => like.CommentId).Select(group => new { CommentId = group.Key, Likes = group.Count() })
            .Join(db.VideoComments.AsNoTracking().Where(comment => comment.RemovedAt == null && comment.HiddenAt == null &&
                    // an answer counts while the comment it answers is still there
                    (comment.ParentId == null || db.VideoComments.Any(parent => parent.Id == comment.ParentId && parent.RemovedAt == null && parent.HiddenAt == null))),
                like => like.CommentId, comment => comment.Id,
                (like, comment) => new { like.Likes, comment.Id, comment.TenantId, comment.AuthorId, comment.FromOperation, comment.Body, comment.SentAt, comment.VideoReference, comment.ParentId })
            .OrderByDescending(item => item.Likes).ThenByDescending(item => item.Id).Take(TopCommentCount).ToListAsync(token);
        var references = perVideo.Select(item => item.Reference).Concat(attentionReferences.Select(item => item.Reference))
            .Concat(topLiked.Select(item => item.VideoReference)).Distinct().ToArray();
        var videoCompanies = (await likes.Where(item => references.Contains(item.VideoReference))
                .GroupBy(item => new { item.VideoReference, item.TenantId })
                .Select(group => new { group.Key.VideoReference, group.Key.TenantId, Likes = group.Count() }).ToListAsync(token))
            .ToLookup(item => item.VideoReference);
        var titles = await db.LearningLessons.AsNoTracking().Where(lesson => references.Contains(lesson.ProviderAssetReference))
            .GroupBy(lesson => lesson.ProviderAssetReference)
            .Select(group => new { group.Key, Title = group.Max(lesson => lesson.Title) }).ToDictionaryAsync(item => item.Key, item => item.Title, token);
        var commentCounts = await comments.Where(item => references.Contains(item.VideoReference)).GroupBy(item => item.VideoReference)
            .Select(group => new { group.Key, Count = group.Count() }).ToDictionaryAsync(item => item.Key, item => item.Count, token);
        var catalogIds = references.Select(CatalogId).OfType<Guid>().ToArray();
        var library = await db.PlatformCourseVideos.AsNoTracking().Where(video => catalogIds.Contains(video.Id))
            .Select(video => new { video.Id, video.Title, video.Provider, video.ThumbnailUpdatedAt, HasPicture = video.ThumbnailContentType != null })
            .ToDictionaryAsync(item => item.Id, token);
        var feedbackRows = await feedbacks.OrderByDescending(item => item.CommentedAt).Take(LatestFeedbackCount)
            .Select(item => new { item.VideoReference, item.TenantId, item.UserId, Body = item.Comment!, At = item.CommentedAt ?? item.LikedAt })
            .ToListAsync(token);
        var authorIds = feedbackRows.Select(item => item.UserId).Concat(topLiked.Select(item => item.AuthorId)).Distinct().ToArray();
        var authors = await db.Users.AsNoTracking().Where(user => authorIds.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, user => user.DisplayName, token);
        string Company(Guid id) => names.GetValueOrDefault(id) ?? "Empresa removida";
        string Person(Guid id) => authors.GetValueOrDefault(id) ?? "Pessoa removida";

        string TitleOf(string reference) =>
            (CatalogId(reference) is Guid id ? library.GetValueOrDefault(id)?.Title : null) ?? titles.GetValueOrDefault(reference) ?? "Vídeo removido";
        string? PictureOf(string reference)
        {
            var external = LessonReference.TryParseExternal(reference, out var provider, out var externalId);
            var video = CatalogId(reference) is Guid id ? library.GetValueOrDefault(id) : null;
            return external && provider == VideoProvider.YouTube ? $"https://i.ytimg.com/vi/{externalId}/hqdefault.jpg"
                : video is { HasPicture: true } ? $"/api/platform/catalog/videos/{video.Id:D}/thumbnail?v={video.ThumbnailUpdatedAt?.ToUnixTimeMilliseconds()}"
                : null;
        }

        // without a picture, a frame of the video itself: our own file, or the sample of the demonstration
        string? FrameOf(string reference) =>
            CatalogId(reference) is Guid id && library.GetValueOrDefault(id) is { } video && video.Provider == "Sipat"
                ? $"/api/platform/catalog/videos/{id:D}/file"
                : Learning.DevelopmentSampleVideoProvider.UrlOf(reference);

        var rows = perVideo.Select(item =>
        {
            LessonReference.TryParseExternal(item.Reference, out var provider, out _);
            return new VideoLikeRow(
                item.Reference,
                TitleOf(item.Reference),
                PictureOf(item.Reference),
                FrameOf(item.Reference),
                provider.ToString(),
                item.Likes,
                Math.Max(watched.GetValueOrDefault(item.Reference), likedEver.GetValueOrDefault(item.Reference)),
                RateOf(item.Reference),
                commentCounts.GetValueOrDefault(item.Reference),
                item.Feedbacks,
                item.Last,
                videoCompanies[item.Reference].OrderByDescending(company => company.Likes).Take(CompaniesPerVideo)
                    .Select(company => new VideoLikeCompany(company.TenantId, Company(company.TenantId), company.Likes)).ToArray());
        }).ToArray();
        var attention = attentionReferences.Select(item => new VideoLikeAttention(item.Reference, TitleOf(item.Reference), PictureOf(item.Reference), FrameOf(item.Reference),
            item.Viewers, likedEver.GetValueOrDefault(item.Reference), item.Rate)).ToArray();
        var latest = feedbackRows
            .Select(item => new VideoLikeWords(Person(item.UserId), Company(item.TenantId), item.Body, item.At, TitleOf(item.VideoReference))).ToArray();
        var topComments = topLiked.Select(item => new VideoLikeTopComment(item.FromOperation ? ChatService.OperationName : Person(item.AuthorId), Company(item.TenantId),
            item.Body, item.SentAt, item.Likes, item.ParentId != null, TitleOf(item.VideoReference), PictureOf(item.VideoReference), FrameOf(item.VideoReference))).ToArray();
        return new VideoLikeReport(total, previous, perVideo.Count, people, commentTotal, replyTotal, commentLikes, feedbackTotal, rate, series, companies, rows, attention, latest,
            topComments);
    }

    /// <summary>
    /// Everything said about one video, in every company or in one, all the time: every feedback of its likes (the newest
    /// first) and every comment under it that is still visible, each with its whole conversation (the oldest answer first).
    /// </summary>
    public async Task<VideoLikeConversation> ConversationAsync(string reference, Guid? companyId, CancellationToken token)
    {
        var feedback = await db.VideoLikes.AsNoTracking()
            .Where(item => item.VideoReference == reference && item.Comment != null && (companyId == null || item.TenantId == companyId))
            .OrderByDescending(item => item.CommentedAt).Take(ConversationLimit)
            .Select(item => new { item.TenantId, item.UserId, Body = item.Comment!, At = item.CommentedAt ?? item.LikedAt }).ToListAsync(token);
        var visible = db.VideoComments.AsNoTracking()
            .Where(item => item.VideoReference == reference && item.RemovedAt == null && item.HiddenAt == null && (companyId == null || item.TenantId == companyId));
        var roots = await visible.Where(item => item.ParentId == null).OrderByDescending(item => item.Id).Take(ConversationLimit)
            .Select(item => new { item.Id, item.TenantId, item.AuthorId, item.FromOperation, item.Body, item.SentAt }).ToListAsync(token);
        var rootIds = roots.Select(item => item.Id).ToArray();
        var replies = (await visible.Where(item => item.ParentId != null && rootIds.Contains(item.ParentId.Value)).OrderBy(item => item.Id)
                .Select(item => new { ParentId = item.ParentId!.Value, item.TenantId, item.AuthorId, item.FromOperation, item.Id, item.Body, item.SentAt }).ToListAsync(token))
            .ToLookup(item => item.ParentId);

        var companyIds = feedback.Select(item => item.TenantId).Concat(roots.Select(item => item.TenantId)).Distinct().ToArray();
        var names = await db.Tenants.AsNoTracking().Where(company => companyIds.Contains(company.Id))
            .ToDictionaryAsync(company => company.Id, company => company.Name, token);
        var authorIds = feedback.Select(item => item.UserId).Concat(roots.Select(item => item.AuthorId))
            .Concat(replies.SelectMany(group => group).Select(item => item.AuthorId)).Distinct().ToArray();
        var authors = await db.Users.AsNoTracking().Where(user => authorIds.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, user => user.DisplayName, token);
        var commentIds = rootIds.Concat(replies.SelectMany(group => group).Select(item => item.Id)).ToArray();
        var likes = await db.CommentLikes.AsNoTracking().Where(like => commentIds.Contains(like.CommentId)).GroupBy(like => like.CommentId)
            .Select(group => new { group.Key, Count = group.Count() }).ToDictionaryAsync(item => item.Key, item => item.Count, token);
        string Company(Guid id) => names.GetValueOrDefault(id) ?? "Empresa removida";
        string Person(Guid id, bool operation = false) => operation ? ChatService.OperationName : authors.GetValueOrDefault(id) ?? "Pessoa removida";

        return new VideoLikeConversation(
            feedback.Select(item => new VideoLikeWords(Person(item.UserId), Company(item.TenantId), item.Body, item.At)).ToArray(),
            roots.Select(item => new VideoLikeThread(Person(item.AuthorId, item.FromOperation), Company(item.TenantId), item.Body, item.SentAt,
                replies[item.Id].Select(reply => new VideoLikeWords(Person(reply.AuthorId, reply.FromOperation), Company(reply.TenantId), reply.Body, reply.SentAt,
                    Likes: likes.GetValueOrDefault(reply.Id))).ToArray(), likes.GetValueOrDefault(item.Id))).ToArray());
    }

    /// <summary>The likes of each day of the period (the last <see cref="ChartDays"/> for all the time), days without likes included.</summary>
    private static async Task<IReadOnlyList<VideoLikeDay>> DaysAsync(IQueryable<VideoLikeEntity> likes, DateOnly today, int? days,
        CancellationToken token)
    {
        var length = days ?? ChartDays;
        var first = today.AddDays(1 - length);
        // the database takes moments in UTC only
        var from = new DateTimeOffset(first.ToDateTime(TimeOnly.MinValue), Brazil).ToUniversalTime();
        var moments = await likes.Where(item => item.LikedAt >= from).Select(item => item.LikedAt).ToListAsync(token);
        var counts = moments.GroupBy(moment => DateOnly.FromDateTime(moment.ToOffset(Brazil).DateTime)).ToDictionary(group => group.Key, group => group.Count());
        return Enumerable.Range(0, length).Select(offset => first.AddDays(offset))
            .Select(day => new VideoLikeDay(day, counts.GetValueOrDefault(day))).ToArray();
    }

    private static Guid? CatalogId(string reference) =>
        reference.StartsWith("catalog:", StringComparison.Ordinal) && Guid.TryParse(reference["catalog:".Length..], out var id) ? id : null;
}
