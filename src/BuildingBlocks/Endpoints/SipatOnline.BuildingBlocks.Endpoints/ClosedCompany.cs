using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.BuildingBlocks.Endpoints;

/// <summary>
/// The door of a company whose last open day has passed. Its administrators come in only to read, and everybody else only
/// for their own certificates; the operation never reaches this rule. A route that answers otherwise says so where it is
/// mapped (<see cref="WhenCompanyCloses"/>): one that says nothing still lets the administrators read, and nobody else.
/// </summary>
public static class ClosedCompany
{
    public const string Code = CompanyAccess.ClosedCode;

    private static readonly PathString Api = "/api";

    /// <summary>Says who the route, or every route of the group, still answers in a closed company.</summary>
    public static TBuilder WhenCompanyCloses<TBuilder>(this TBuilder builder, StillAnswers who) where TBuilder : IEndpointConventionBuilder =>
        builder.WithMetadata(new AnswersWhenClosed(who));

    /// <summary>
    /// Whether the request goes on in a closed company. Pages outside /api always load: the screen shows why. Where the route
    /// says nothing, a collaborator stops, an administrator only reads, and who is not signed in goes on: to the login, or to
    /// the refusal of a route that asks for a session.
    /// </summary>
    public static bool Lets(HttpContext context, bool administrator)
    {
        if (!context.Request.Path.StartsWithSegments(Api, StringComparison.OrdinalIgnoreCase)) return true;
        var route = context.GetEndpoint()?.Metadata;
        var still = route?.GetMetadata<AnswersWhenClosed>()?.Who;
        if (context.User.Identity?.IsAuthenticated is not true)
            return still is not StillAnswers.NoOne || route?.GetMetadata<IAllowAnonymous>() is null;
        if (!administrator) return still is StillAnswers.Everyone or StillAnswers.Collaborators;
        return still is null ? !HttpWrites.IsWrite(context.Request.Method) : still is StillAnswers.Everyone or StillAnswers.Administrators;
    }

    /// <summary>The refusal, shaped like the plan's: 403, the code, the last open day as yyyy-MM-dd and the company's name.</summary>
    public static ProblemHttpResult Refused(DateOnly until, string company) => TypedResults.Problem(
        statusCode: StatusCodes.Status403Forbidden,
        title: Code,
        detail: CompanyAccessWords.Closed(until, company),
        extensions: new Dictionary<string, object?>
        {
            ["code"] = Code,
            ["accessUntil"] = until.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ["company"] = company
        });
}
