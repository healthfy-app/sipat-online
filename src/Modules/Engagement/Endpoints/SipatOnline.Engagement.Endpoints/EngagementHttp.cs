using Microsoft.AspNetCore.Http;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;

namespace SipatOnline.Engagement.Endpoints;

/// <summary>How the chat, the comments and the help answer: what is read is never kept by the browser, and what only says it is done has no body.</summary>
public static class EngagementHttp
{
    public static IResult Shown<T>(Result<T> result) where T : notnull => result.ToHttp(value => Results.Ok(value));

    public static IResult Done(Result<bool> result) => result.ToHttp(_ => Results.NoContent());

    public static IResult Fresh<T>(HttpContext context, Result<T> result) where T : notnull
    {
        context.Response.Headers.CacheControl = "no-store";
        return Shown(result);
    }
}
