using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain.Plans;

namespace SipatOnline.BuildingBlocks.Endpoints;

/// <summary>
/// What the company's plan holds back, refused on the server and not only hidden on the screen. The answer carries the
/// plan that has it, so the page offers the upgrade instead of an error.
/// </summary>
public static class PlanGate
{
    public const string Code = PlanRefusal.PlanRequired;

    /// <summary>
    /// Only a company whose plan has the feature gets through. The operation does: it sells the plan, sets things up for
    /// the company and puts them right, whatever the plan is. The route carries the feature as metadata, so the route
    /// contract shows which plan each one asks for.
    /// </summary>
    public static TBuilder RequirePlan<TBuilder>(this TBuilder builder, PlanFeature feature) where TBuilder : IEndpointConventionBuilder =>
        builder.WithMetadata(new RequiresPlan(feature)).AddEndpointFilter(async (context, next) =>
        {
            var services = context.HttpContext.RequestServices;
            if (services.GetRequiredService<ICurrentActor>().IsInRole(PlatformRoles.PlatformOperator)) return await next(context);
            var plan = await services.GetRequiredService<ICompanyPlans>().CurrentAsync(context.HttpContext.RequestAborted);
            return PlanFeatures.Includes(plan, feature) ? await next(context) : Refused(feature);
        });

    public static ProblemHttpResult Refused(PlanFeature feature, string? detail = null, string code = Code) =>
        Refused(detail is null ? PlanRefusal.Of(feature) with { Code = code } : new PlanRefusal(feature, detail, code));

    public static ProblemHttpResult Refused(PlanRefusal refusal) => TypedResults.Problem(
        statusCode: StatusCodes.Status403Forbidden,
        title: refusal.Code,
        detail: refusal.Message,
        extensions: new Dictionary<string, object?>
        {
            ["code"] = refusal.Code,
            ["plan"] = PlanFeatures.From(refusal.Feature).ToString(),
            ["feature"] = refusal.Feature.ToString().ToLowerInvariant()
        });
}
