using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Engagement.Application.Comments.Likes;
using SipatOnline.Engagement.Application.Comments.Likes.CompanyReport;
using SipatOnline.Engagement.Application.Comments.Moderation;
using SipatOnline.Engagement.Application.Comments.Threads;

namespace SipatOnline.Engagement.Endpoints.Comments;

/// <summary>
/// The comments under the videos: what a participant reads and writes while taking a training, and the company's
/// moderation of them (its administrators, or the operation inside the company).
/// </summary>
public static class CommentEndpoints
{
    // a thousand characters with every one of them escaped still fits
    private const int BodyLimit = 32 * 1024;

    public static IEndpointRouteBuilder MapCommentEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var participant = endpoints.MapGroup("/api/learning").RequireAuthorization("ParticipateInLearning").WithTags("Comments");
        // the page of a video closes with the company; what the panel reads of the comments does not
        var video = participant.MapGroup("/tracks/{trackId:guid}/lessons/{lessonId:guid}").WhenCompanyCloses(StillAnswers.NoOne);
        MapConversation(participant, video);
        MapVideoLikes(participant, video);
        MapManyCompanies(endpoints);
        MapCompanyLikes(endpoints.MapGroup("/api/admin/video-likes").RequireAuthorization("ManageCompany").WithTags("Video likes"));
        endpoints.MapLikeLists();
        MapDesk(endpoints.MapGroup("/api/admin/comments").RequireAuthorization("ManageUnits").RequirePlan(PlanFeature.Comments).WithTags("Comments moderation"));
        return endpoints;
    }

    /// <summary>The comments under a video: a page of them, the answers of one, and what a participant writes, takes back, reports and likes.</summary>
    private static void MapConversation(RouteGroupBuilder participant, RouteGroupBuilder video)
    {
        video.MapGet("/comments", async (Guid trackId, Guid lessonId, long? before,
            HttpContext context, IUseCase<VideoCommentsQuery, VideoCommentPage> list, CancellationToken token) =>
            EngagementHttp.Fresh(context, await list.HandleAsync(new VideoCommentsQuery(trackId, lessonId, before), token)));
        video.MapPost("/comments", async (Guid trackId, Guid lessonId,
            CommentSendRequest request, IUseCase<SendCommentCommand, VideoComment> send, CancellationToken token) =>
            EngagementHttp.Shown(await send.HandleAsync(new SendCommentCommand(trackId, lessonId, request.Text, request.ParentId), token)))
            .WithMetadata(new RequestSizeLimitAttribute(BodyLimit));
        participant.MapGet("/comments/{commentId:long}/replies", async (long commentId, long? after, HttpContext context,
            IUseCase<CommentRepliesQuery, IReadOnlyList<VideoComment>> replies, CancellationToken token) =>
            EngagementHttp.Fresh(context, await replies.HandleAsync(new CommentRepliesQuery(commentId, after), token)));
        participant.MapPost("/comments/{commentId:long}/remove", async (long commentId, IUseCase<RemoveCommentCommand, Done> remove, CancellationToken token) =>
            EngagementHttp.Done(await remove.HandleAsync(new RemoveCommentCommand(commentId), token)));
        participant.MapPost("/comments/{commentId:long}/report", async (long commentId, CommentReportRequest request, IUseCase<ReportCommentCommand, Done> report,
            CancellationToken token) => EngagementHttp.Done(await report.HandleAsync(new ReportCommentCommand(commentId, request.Category), token)));
        participant.MapPut("/comments/{commentId:long}/like", async (long commentId, VideoLikeRequest request, IUseCase<LikeCommentCommand, CommentLike> like,
            CancellationToken token) => EngagementHttp.Shown(await like.HandleAsync(new LikeCommentCommand(commentId, request.Liked), token)));
    }

    /// <summary>The like under a video (there is no dislike), and the marks of what the person liked or wrote on their list of videos.</summary>
    private static void MapVideoLikes(RouteGroupBuilder participant, RouteGroupBuilder video)
    {
        video.MapGet("/like", async (Guid trackId, Guid lessonId, HttpContext context,
            IUseCase<VideoLikeQuery, VideoLike> like, CancellationToken token) =>
            EngagementHttp.Fresh(context, await like.HandleAsync(new VideoLikeQuery(trackId, lessonId), token)));
        video.MapPut("/like", async (Guid trackId, Guid lessonId, VideoLikeRequest request,
            IUseCase<SaveVideoLikeCommand, VideoLike> save, CancellationToken token) =>
            EngagementHttp.Shown(await save.HandleAsync(new SaveVideoLikeCommand(trackId, lessonId, request.Liked), token)));
        // the comment of the like: read by the person, the company's administrator and the operation; not one of the comments under the video
        video.MapPut("/like/comment", async (Guid trackId, Guid lessonId,
            CommentSendRequest request, IUseCase<LikeFeedbackCommand, VideoLike> feedback, CancellationToken token) =>
            EngagementHttp.Shown(await feedback.HandleAsync(new LikeFeedbackCommand(trackId, lessonId, request.Text), token)))
            .WithMetadata(new RequestSizeLimitAttribute(BodyLimit));
        participant.MapGet("/video-reactions", async (HttpContext context, IUseCase<MyReactionsQuery, IReadOnlyList<MyVideoReaction>> mine, CancellationToken token) =>
            EngagementHttp.Fresh(context, await mine.HandleAsync(new MyReactionsQuery(), token)));
    }

    /// <summary>
    /// The likes and comments of many companies: every company for the operation, at its address; a partner's companies for
    /// its managers (and the operation seeing as it), at the partner's. The same pages, and who asks decides the companies
    /// (ICompanyAudience). What does not read as a company or a number of days is no filter at all, never an error.
    /// </summary>
    private static void MapManyCompanies(IEndpointRouteBuilder endpoints)
    {
        Delegate likes = async (string? companyId, string? days, HttpContext context, IUseCase<VideoLikeReportQuery, VideoLikeReport> report, CancellationToken token) =>
            EngagementHttp.Fresh(context, (await report.HandleAsync(new VideoLikeReportQuery(CompanyOf(companyId), int.TryParse(days, out var length) ? length : null), token))
                // the operation opens the covers at its own address; a partner has only its companies'
                .Map(found => context.User.IsInRole(PlatformRoles.PlatformOperator) ? found : found.WithPartnerAddresses()));
        // everything said about one video: every feedback of its likes and every comment under it, with the answers
        Delegate conversation = async (string? reference, string? companyId, HttpContext context,
            IUseCase<VideoLikeConversationQuery, VideoLikeConversation> said, CancellationToken token) =>
            EngagementHttp.Fresh(context, await said.HandleAsync(new VideoLikeConversationQuery(reference ?? string.Empty, CompanyOf(companyId)), token));
        // the comments of each company in numbers: which one has a question or a report waiting
        Delegate comments = async (HttpContext context, IUseCase<CompanyCommentsQuery, IReadOnlyList<CompanyComments>> list, CancellationToken token) =>
            EngagementHttp.Fresh(context, await list.HandleAsync(new CompanyCommentsQuery(), token));
        foreach (var (root, policy) in new[] { ("/api/platform", "ManagePlatform"), ("/api/partner", "SeePartner") })
        {
            endpoints.MapGet(root + "/video-likes", likes).RequireAuthorization(policy).WithTags("Video likes");
            endpoints.MapGet(root + "/video-likes/conversation", conversation).RequireAuthorization(policy).WithTags("Video likes");
            endpoints.MapGet(root + "/comments", comments).RequireAuthorization(policy).WithTags("Comments");
        }
    }

    /// <summary>The company's administrator reads the likes of their own company: no company is asked for, it is the session's.</summary>
    private static void MapCompanyLikes(RouteGroupBuilder companyLikes)
    {
        companyLikes.MapGet("", async (string? days, HttpContext context, IUseCase<CompanyVideoLikeReportQuery, VideoLikeReport> report, CancellationToken token) =>
            EngagementHttp.Fresh(context, (await report.HandleAsync(new CompanyVideoLikeReportQuery(int.TryParse(days, out var length) ? length : null), token))
                .Map(found => found.WithCompanyAddresses())));
        companyLikes.MapGet("/conversation", async (string? reference, HttpContext context,
            IUseCase<CompanyVideoLikeConversationQuery, VideoLikeConversation> conversation, CancellationToken token) =>
            EngagementHttp.Fresh(context, await conversation.HandleAsync(new CompanyVideoLikeConversationQuery(reference ?? string.Empty), token)));
    }

    /// <summary>The moderation's desk: what waits for it, what it decides, and who it silences.</summary>
    private static void MapDesk(RouteGroupBuilder admin)
    {
        // view: all | questions | reported | removed
        admin.MapGet("", async (string? view, Guid? trainingId, Guid? unitId, bool? unplaced, string? q, long? before, HttpContext context,
            IUseCase<CommentDeskQuery, CommentDesk> desk, CancellationToken token) =>
            EngagementHttp.Fresh(context, await desk.HandleAsync(new CommentDeskQuery(new CommentDeskFilter(view, trainingId, PeopleScope.Asked(unitId, unplaced), q, before)), token)));
        admin.MapGet("/attention", async (HttpContext context, IUseCase<CommentAttentionQuery, CommentAttention> attention, CancellationToken token) =>
            EngagementHttp.Fresh(context, await attention.HandleAsync(new CommentAttentionQuery(), token)));
        admin.MapPut("/settings", async (CommentSettings request, IUseCase<CommentSettingsCommand, CommentSettings> save, CancellationToken token) =>
            EngagementHttp.Shown(await save.HandleAsync(new CommentSettingsCommand(request), token))).RequireAuthorization("ManageCompany");
        admin.MapPost("/{commentId:long}/replies", async (long commentId, CommentSendRequest request, IUseCase<ReplyCommentCommand, ModeratedComment> reply,
            CancellationToken token) => EngagementHttp.Shown(await reply.HandleAsync(new ReplyCommentCommand(commentId, request.Text), token)))
            .WithMetadata(new RequestSizeLimitAttribute(BodyLimit));
        admin.MapModeration("remove", id => new RemoveModeratedCommentCommand(id));
        admin.MapModeration("keep", id => new KeepCommentCommand(id));
        admin.MapModeration("release", id => new ReleaseCommentCommand(id));
        admin.MapGet("/muted", async (HttpContext context, IUseCase<MutedPeopleQuery, IReadOnlyList<CommentMuted>> muted, CancellationToken token) =>
            EngagementHttp.Fresh(context, await muted.HandleAsync(new MutedPeopleQuery(), token)));
        admin.MapPut("/muted/{userId:guid}", async (Guid userId, CommentMuteRequest request, IUseCase<MutePersonCommand, Done> mute, CancellationToken token) =>
            EngagementHttp.Done(await mute.HandleAsync(new MutePersonCommand(userId, request.Muted), token)));
    }

    /// <summary>One thing the moderation does to one comment.</summary>
    private static void MapModeration<TCommand>(this RouteGroupBuilder admin, string action, Func<long, TCommand> command) =>
        admin.MapPost($"/{{commentId:long}}/{action}", async (long commentId, IUseCase<TCommand, Done> moderate, CancellationToken token) =>
            EngagementHttp.Done(await moderate.HandleAsync(command(commentId), token)));

    private static Guid? CompanyOf(string? value) => Guid.TryParse(value, out var id) ? id : null;
}
