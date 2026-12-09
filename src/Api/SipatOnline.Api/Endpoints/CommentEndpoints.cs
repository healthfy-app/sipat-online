using Microsoft.AspNetCore.Mvc;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Comments;
using SipatOnline.Engagement.Infrastructure.Comments;

namespace SipatOnline.Api.Endpoints;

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
        participant.MapGet("/tracks/{trackId:guid}/lessons/{lessonId:guid}/comments", async (Guid trackId, Guid lessonId, long? before,
            HttpContext context, CommentService service, CancellationToken token) =>
            Fresh(context, await service.ListAsync(trackId, lessonId, before, token)));
        participant.MapPost("/tracks/{trackId:guid}/lessons/{lessonId:guid}/comments", async (Guid trackId, Guid lessonId,
            CommentSendRequest request, CommentService service, CancellationToken token) =>
            Answer(await service.SendAsync(trackId, lessonId, request.Text, request.ParentId, token)))
            .WithMetadata(new RequestSizeLimitAttribute(BodyLimit));
        participant.MapGet("/comments/{commentId:long}/replies", async (long commentId, long? after, HttpContext context,
            CommentService service, CancellationToken token) => Fresh(context, await service.RepliesAsync(commentId, after, token)));
        participant.MapPost("/comments/{commentId:long}/remove", async (long commentId, CommentService service, CancellationToken token) =>
            Answer(await service.RemoveAsync(commentId, token)));
        participant.MapPost("/comments/{commentId:long}/report", async (long commentId, CommentReportRequest request, CommentService service,
            CancellationToken token) => Answer(await service.ReportAsync(commentId, request.Category, token)));
        participant.MapPut("/comments/{commentId:long}/like", async (long commentId, VideoLikeRequest request, CommentService service,
            CancellationToken token) => Answer(await service.LikeAsync(commentId, request.Liked, token)));
        // the like under a video (there is no dislike), and the marks of what the person liked or wrote on their list of videos
        participant.MapGet("/tracks/{trackId:guid}/lessons/{lessonId:guid}/like", async (Guid trackId, Guid lessonId, HttpContext context,
            VideoLikeService service, CancellationToken token) => Fresh(context, await service.GetAsync(trackId, lessonId, token)));
        participant.MapPut("/tracks/{trackId:guid}/lessons/{lessonId:guid}/like", async (Guid trackId, Guid lessonId, VideoLikeRequest request,
            VideoLikeService service, CancellationToken token) => Answer(await service.SaveAsync(trackId, lessonId, request.Liked, token)));
        // the comment of the like: private to the person and the operation, not one of the comments under the video
        participant.MapPut("/tracks/{trackId:guid}/lessons/{lessonId:guid}/like/comment", async (Guid trackId, Guid lessonId,
            CommentSendRequest request, VideoLikeService service, CancellationToken token) =>
            Answer(await service.CommentAsync(trackId, lessonId, request.Text, token)))
            .WithMetadata(new RequestSizeLimitAttribute(BodyLimit));
        participant.MapGet("/video-reactions", async (HttpContext context, VideoLikeService service, CancellationToken token) =>
            Fresh(context, await service.MineAsync(token)));

        // the operation sees the likes of every company: which videos are liked, how much, where, and what was said
        endpoints.MapGet("/api/platform/video-likes", async (string? companyId, string? days, HttpContext context, VideoLikeReportService service,
            CancellationToken token) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            // what does not read as a company or a number of days is no filter at all, never an error
            return Results.Ok(await service.ReportAsync(CompanyOf(companyId), int.TryParse(days, out var length) ? length : null, token));
        }).RequireAuthorization("ManagePlatform").WithTags("Video likes");
        // everything said about one video: every feedback of its likes and every comment under it, with the answers
        endpoints.MapGet("/api/platform/video-likes/conversation", async (string? reference, string? companyId, HttpContext context,
            VideoLikeReportService service, CancellationToken token) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return Results.Ok(await service.ConversationAsync(reference ?? string.Empty, CompanyOf(companyId), token));
        }).RequireAuthorization("ManagePlatform").WithTags("Video likes");

        var admin = endpoints.MapGroup("/api/admin/comments").RequireAuthorization("ManageUnits").RequirePlan(PlanFeature.Comments).WithTags("Comments moderation");
        // view: all | questions | reported | removed
        admin.MapGet("", async (string? view, Guid? trainingId, Guid? unitId, bool? unplaced, string? q, long? before, HttpContext context,
            CommentModerationService service, CancellationToken token) =>
            Fresh(context, await service.ListAsync(view, trainingId, PeopleScope.Asked(unitId, unplaced), q, before, token)));
        admin.MapGet("/attention", async (HttpContext context, CommentModerationService service, CancellationToken token) =>
            Fresh(context, await service.AttentionAsync(token)));
        admin.MapPut("/settings", async (CommentSettings request, CommentModerationService service, CancellationToken token) =>
            Answer(await service.SaveSettingsAsync(request, token))).RequireAuthorization("ManageCompany");
        admin.MapPost("/{commentId:long}/replies", async (long commentId, CommentSendRequest request, CommentModerationService service,
            CancellationToken token) => Answer(await service.ReplyAsync(commentId, request.Text, token)))
            .WithMetadata(new RequestSizeLimitAttribute(BodyLimit));
        admin.MapPost("/{commentId:long}/remove", async (long commentId, CommentModerationService service, CancellationToken token) =>
            Answer(await service.RemoveAsync(commentId, token)));
        admin.MapPost("/{commentId:long}/keep", async (long commentId, CommentModerationService service, CancellationToken token) =>
            Answer(await service.KeepAsync(commentId, token)));
        admin.MapPost("/{commentId:long}/release", async (long commentId, CommentModerationService service, CancellationToken token) =>
            Answer(await service.ReleaseAsync(commentId, token)));
        admin.MapGet("/muted", async (HttpContext context, CommentModerationService service, CancellationToken token) =>
            Fresh(context, await service.MutedAsync(token)));
        admin.MapPut("/muted/{userId:guid}", async (Guid userId, CommentMuteRequest request, CommentModerationService service,
            CancellationToken token) => Answer(await service.MuteAsync(userId, request.Muted, token)));

        return endpoints;
    }

    private static Guid? CompanyOf(string? value) => Guid.TryParse(value, out var id) ? id : null;

    private static IResult Fresh<T>(HttpContext context, Result<T> result) where T : notnull
    {
        context.Response.Headers.CacheControl = "no-store";
        return Answer(result);
    }

    private static IResult Answer<T>(Result<T> result) where T : notnull =>
        result.IsSuccess ? result.Value is bool ? Results.NoContent() : Results.Ok(result.Value) : ToProblem(result.Error);

    private static IResult ToProblem(DomainError error) => Results.Problem(
        statusCode: error.Code switch
        {
            "comments.unavailable" or "comments.forbidden" or "comments.muted" => StatusCodes.Status403Forbidden,
            "comments.not_found" => StatusCodes.Status404NotFound,
            "comments.word.blocked" or "comments.unsafe" => StatusCodes.Status422UnprocessableEntity,
            "comments.too_fast" => StatusCodes.Status429TooManyRequests,
            _ => StatusCodes.Status400BadRequest
        },
        title: error.Code,
        detail: error.Message,
        extensions: new Dictionary<string, object?> { ["code"] = error.Code });
}

public sealed record CommentSendRequest(string? Text, long? ParentId = null);

public sealed record CommentReportRequest(string? Category);

public sealed record VideoLikeRequest(bool Liked);

public sealed record CommentMuteRequest(bool Muted);
