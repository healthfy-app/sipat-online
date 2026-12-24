using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.BuildingBlocks.Endpoints;

/// <summary>
/// The one translation of a refusal into HTTP: the kind of the error decides the status, the code goes in the title
/// and in <c>code</c>, and the message is the detail the page shows. What the plan holds back also says which plan has it.
/// </summary>
public static class ErrorResults
{
    public static ProblemHttpResult Problem(DomainError error) =>
        error is PlanRefusal refusal ? PlanGate.Refused(refusal) : Problem(error, StatusOf(error.Kind));

    /// <summary>The same body, with another status.</summary>
    public static ProblemHttpResult Problem(DomainError error, int statusCode) => TypedResults.Problem(
        statusCode: statusCode,
        title: error.Code,
        detail: error.Message,
        extensions: new Dictionary<string, object?> { ["code"] = error.Code });

    public static int StatusOf(ErrorKind kind) => kind switch
    {
        ErrorKind.Validation => StatusCodes.Status400BadRequest,
        ErrorKind.Forbidden => StatusCodes.Status403Forbidden,
        ErrorKind.NotFound => StatusCodes.Status404NotFound,
        ErrorKind.Conflict => StatusCodes.Status409Conflict,
        ErrorKind.Gone => StatusCodes.Status410Gone,
        ErrorKind.TooLarge => StatusCodes.Status413PayloadTooLarge,
        ErrorKind.Unprocessable => StatusCodes.Status422UnprocessableEntity,
        ErrorKind.TooManyRequests => StatusCodes.Status429TooManyRequests,
        ErrorKind.Unavailable => StatusCodes.Status503ServiceUnavailable,
        ErrorKind.Unauthorized => StatusCodes.Status401Unauthorized,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Every kind of error has a status of its own.")
    };
}
