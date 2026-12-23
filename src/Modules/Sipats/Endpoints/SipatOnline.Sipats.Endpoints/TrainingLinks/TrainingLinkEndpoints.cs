using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Sipats.Application.TrainingLinks;

namespace SipatOnline.Sipats.Endpoints.TrainingLinks;

/// <summary>Where the link of a training leads, for whoever opens it at an address that is not its company's.</summary>
public static class TrainingLinkEndpoints
{
    public static IEndpointRouteBuilder MapTrainingLinkEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/training-links/{sipatId:guid}", async (
                Guid sipatId,
                IUseCase<GetTrainingAddressQuery, TrainingAddress> getAddress,
                CancellationToken cancellationToken) =>
            // nothing is said of a training that has no address to give, not even why
            await getAddress.HandleAsync(new GetTrainingAddressQuery(sipatId), cancellationToken) is { IsSuccess: true } found
                ? Results.Ok(found.Value)
                : Results.NotFound())
            .AllowAnonymous()
            .RequireRateLimiting(OpenDoorRate.Policy)
            .WithTags("Learning");
        return endpoints;
    }
}
