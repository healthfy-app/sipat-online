using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Engagement.Application.Comments.Likes;
using SipatOnline.Engagement.Application.Comments.Observation;

namespace SipatOnline.Engagement.Endpoints.Comments;

/// <summary>
/// What a company's people say of the videos and how many liked each, for the operation to look at in the participants'
/// pages: the answers of <c>/api/learning</c>, of nobody in particular. There is nothing here to send.
/// </summary>
public static class ObservedCommentEndpoints
{
    public static IEndpointRouteBuilder MapObservedCommentEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var observed = endpoints.MapGroup("/api/admin/observation").RequireAuthorization("ManagePlatform").WithTags("Observation");
        var video = observed.MapGroup("/tracks/{trackId:guid}/lessons/{lessonId:guid}");
        video.MapGet("/like", async (Guid trackId, Guid lessonId, HttpContext context, IUseCase<ObservedLikeQuery, VideoLike> like, CancellationToken token) =>
            EngagementHttp.Fresh(context, await like.HandleAsync(new ObservedLikeQuery(trackId, lessonId), token)));
        video.MapGet("/comments", async (Guid trackId, Guid lessonId, long? before,
            HttpContext context, IUseCase<ObservedCommentsQuery, VideoCommentPage> list, CancellationToken token) =>
            EngagementHttp.Fresh(context, await list.HandleAsync(new ObservedCommentsQuery(trackId, lessonId, before), token)));
        observed.MapGet("/comments/{commentId:long}/replies", async (long commentId, long? after, HttpContext context,
            IUseCase<ObservedRepliesQuery, IReadOnlyList<VideoComment>> replies, CancellationToken token) =>
            EngagementHttp.Fresh(context, await replies.HandleAsync(new ObservedRepliesQuery(commentId, after), token)));
        return endpoints;
    }
}
