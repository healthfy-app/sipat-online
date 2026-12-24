using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;

namespace SipatOnline.Engagement.Endpoints;

/// <summary>How the chat, the comments and the help answer: what is read is never kept by the browser, and what only says it is done has no body.</summary>
public static class EngagementHttp
{
    public static Results<Ok<T>, ProblemHttpResult> Shown<T>(Result<T> result) where T : notnull => result.ToHttp(value => TypedResults.Ok(value));

    public static Results<NoContent, ProblemHttpResult> Done(Result<Done> result) => result.ToHttp(_ => TypedResults.NoContent());

    public static Results<Ok<T>, ProblemHttpResult> Fresh<T>(HttpContext context, Result<T> result) where T : notnull
    {
        context.Response.Headers.CacheControl = "no-store";
        return Shown(result);
    }
}
