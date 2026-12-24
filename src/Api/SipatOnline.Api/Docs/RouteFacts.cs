using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.RateLimiting;
using SipatOnline.Api.Middleware;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;

namespace SipatOnline.Api.Docs;

/// <summary>What a route says of itself where it is mapped: its door, its plan, its limits and the use case behind it.</summary>
internal sealed class RouteFacts(ApiDescription route)
{
    private readonly IList<object> said = route.ActionDescriptor.EndpointMetadata;

    public PathString Path { get; } = "/" + route.RelativePath?.TrimStart('/');

    /// <summary>What it is about, in the code: the tag nearest to the route.</summary>
    public string? Tag => Last<ITagsMetadata>()?.Tags.LastOrDefault();

    /// <summary>The permissions it asks for, all of them: none when any session will do, and null when it asks for no session.</summary>
    public IReadOnlyCollection<string>? Permissions
    {
        get
        {
            var doors = said.OfType<IAuthorizeData>().ToArray();
            return doors.Length == 0 || said.OfType<IAllowAnonymous>().Any() ? null : [.. doors.Select(door => door.Policy).OfType<string>()];
        }
    }

    public CompanyPlan? Plan => Last<RequiresPlan>() is { } plan ? PlanFeatures.From(plan.Feature) : null;

    public StillAnswers? WhenClosed => Last<AnswersWhenClosed>()?.Who;

    public bool IsLimited => Last<EnableRateLimitingAttribute>() is not null;

    public long? BodyLimit => Last<IRequestSizeLimitMetadata>()?.MaxRequestBodySize;

    /// <summary>The answers that come in more than one shape, by code: a ranking of people, of groups, or closed.</summary>
    public IEnumerable<IGrouping<int, Type>> Shapes => said.OfType<IProducesResponseTypeMetadata>()
        .Where(answer => answer.Type is not null)
        .GroupBy(answer => answer.StatusCode, answer => answer.Type!)
        .Where(same => same.Distinct().Skip(1).Any());

    /// <summary>The operation calls it from inside a company, which it names in a header.</summary>
    public bool TakesCompany => PlatformCompanyContextMiddleware.IsOfTheAdministration(Path);

    /// <summary>The use case it hands the request to: the one that says, in its comment, what the route is for.</summary>
    public Type? UseCase => said.OfType<System.Reflection.MethodInfo>().LastOrDefault()?.GetParameters()
        .Select(parameter => parameter.ParameterType)
        .FirstOrDefault(type => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IUseCase<,>)) is { } asked
            ? asked.GetGenericArguments()[0].Assembly.GetTypes().FirstOrDefault(type => type is { IsClass: true, IsAbstract: false } && type.IsAssignableTo(asked))
            : null;

    private T? Last<T>() where T : class => said.OfType<T>().LastOrDefault();
}
