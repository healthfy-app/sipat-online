using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Identity.Application.Import;

namespace SipatOnline.Identity.Endpoints.Import;

/// <summary>The HR sheet of participants, previewed or saved, by who administers the company or a unit of it.</summary>
public static class ImportEndpoints
{
    public static IEndpointRouteBuilder MapImportEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/admin/users")
            .WithTags("User management")
            .RequireAuthorization("ManageUnits");

        group.MapPost("/import", async (
                ImportRequest request,
                IUseCase<ImportParticipantsCommand, ImportResult> import,
                CancellationToken cancellationToken) =>
            (await import.HandleAsync(
                    new ImportParticipantsCommand(request.DryRun, request.Rows, request.CreateOnly, request.DefaultUnitId),
                    cancellationToken))
                .ToHttp(result => TypedResults.Ok(result)))
            .WithName("ImportParticipants");

        return endpoints;
    }
}
