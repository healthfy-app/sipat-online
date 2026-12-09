using Microsoft.AspNetCore.Http;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.BuildingBlocks.Endpoints;

/// <summary>What a route answers for a result: the success it chooses, or the refusal through the one translator.</summary>
public static class ResultHttp
{
    public static IResult ToHttp<T>(this Result<T> result, Func<T, IResult> success) where T : notnull =>
        result.IsSuccess ? success(result.Value) : ErrorResults.Problem(result.Error);
}
