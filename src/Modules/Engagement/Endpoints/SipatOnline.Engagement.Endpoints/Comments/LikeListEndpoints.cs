using System.Globalization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Engagement.Application.Comments.Likes.Lists;

namespace SipatOnline.Engagement.Endpoints.Comments;

/// <summary>
/// Who is behind each number of the page of the likes, by name. The same lists tell a company of itself, whatever company
/// is asked for, and tell the operation and a partner of the companies each one reads. Like the numbers, what does not read
/// as a day or as a number of days is no filter at all, never an error.
/// </summary>
internal static class LikeListEndpoints
{
    public static void MapLikeLists(this IEndpointRouteBuilder endpoints)
    {
        Map(endpoints.MapGroup("/api/admin/video-likes").RequireAuthorization("ManageCompany"), _ => LikesOf.ThisCompany);
        Map(endpoints.MapGroup("/api/platform/video-likes").RequireAuthorization("ManagePlatform"), LikesOf.Companies);
        Map(endpoints.MapGroup("/api/partner/video-likes").RequireAuthorization("SeePartner"), LikesOf.Companies);
    }

    private static void Map(RouteGroupBuilder likes, Func<Guid?, LikesOf> whose)
    {
        likes.WithTags("Video likes");
        likes.MapGet("/given", async (Guid? companyId, int? days, string? day, string? reference, bool? withWords, [AsParameters] ListRequest list, HttpContext context,
            IUseCase<VideoLikesQuery, Page<GivenLike>> find, CancellationToken token) =>
            EngagementHttp.Fresh(context, await find.HandleAsync(new VideoLikesQuery(whose(companyId), list.Asked(), days, DayOf(day), reference, withWords == true), token)));
        likes.MapGet("/people", async (Guid? companyId, int? days, [AsParameters] ListRequest list, HttpContext context,
            IUseCase<VideoLikersQuery, Page<Liker>> find, CancellationToken token) =>
            EngagementHttp.Fresh(context, await find.HandleAsync(new VideoLikersQuery(whose(companyId), list.Asked(), days), token)));
        likes.MapGet("/watchers", async (Guid? companyId, string reference, [AsParameters] ListRequest list, HttpContext context,
            IUseCase<VideoWatchersQuery, Page<VideoWatcher>> find, CancellationToken token) =>
            EngagementHttp.Fresh(context, await find.HandleAsync(new VideoWatchersQuery(whose(companyId), list.Asked(), reference), token)));
        likes.MapGet("/comments", async (Guid? companyId, int? days, bool? liked, [AsParameters] ListRequest list, HttpContext context,
            IUseCase<LikedCommentsQuery, Page<LikedComment>> find, CancellationToken token) =>
            EngagementHttp.Fresh(context, await find.HandleAsync(new LikedCommentsQuery(whose(companyId), list.Asked(), days, liked == true), token)));
        likes.MapGet("/comments/{commentId:long}/likes", async (long commentId, Guid? companyId, int? days, [AsParameters] ListRequest list, HttpContext context,
            IUseCase<CommentLikersQuery, Page<CommentLiker>> find, CancellationToken token) =>
            EngagementHttp.Fresh(context, await find.HandleAsync(new CommentLikersQuery(whose(companyId), list.Asked(), commentId, days), token)));
    }

    private static DateOnly? DayOf(string? value) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) ? day : null;
}
