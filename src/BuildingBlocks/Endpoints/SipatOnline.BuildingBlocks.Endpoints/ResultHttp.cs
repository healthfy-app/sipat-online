using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.BuildingBlocks.Endpoints;

/// <summary>
/// What a route answers for a result: the success it chooses, or the refusal through the one translator. The success is
/// said by its type, which is where the page of the API reads what each route gives back.
/// </summary>
public static class ResultHttp
{
    public static Results<TSuccess, ProblemHttpResult> ToHttp<T, TSuccess>(this Result<T> result, Func<T, TSuccess> success)
        where T : notnull where TSuccess : IResult
    {
        if (!result.IsSuccess) return ErrorResults.Problem(result.Error);
        return success(result.Value);
    }
}
