using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Identity.Application.Signup.Roster;
using SipatOnline.Identity.Domain.Signup.Roster;

namespace SipatOnline.Identity.Endpoints.Signup;

/// <summary>The HR list, of who administers the whole company.</summary>
public static class SignupRosterEndpoints
{
    public static IEndpointRouteBuilder MapSignupRosterEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var listed = endpoints.MapGroup("/api/admin/signup/roster").RequireAuthorization("ManageUnits").RequireAuthorization("ManageCompany").WithTags("Signup administration");
        listed.MapGet("", async (string? q, bool? missing, int? offset, IUseCase<ListSignupRosterQuery, SignupRosterPage> list, CancellationToken cancellationToken) =>
            (await list.HandleAsync(new ListSignupRosterQuery(q, missing ?? false, offset ?? 0), cancellationToken)).ToHttp(value => TypedResults.Ok(value)));
        listed.MapPost("", async (SignupRosterRequest request, IUseCase<AddSignupRosterCommand, SignupRosterResult> add, CancellationToken cancellationToken) =>
            (await add.HandleAsync(new AddSignupRosterCommand(request.DryRun, request.Rows), cancellationToken)).ToHttp(value => TypedResults.Ok(value)));
        listed.MapDelete("/{id:guid}", async (Guid id, IUseCase<RemoveSignupRosterLineCommand, Done> remove, CancellationToken cancellationToken) =>
            (await remove.HandleAsync(new RemoveSignupRosterLineCommand(id), cancellationToken)).ToHttp(_ => TypedResults.NoContent()));
        listed.MapDelete("", async (IUseCase<ClearSignupRosterCommand, int> clear, CancellationToken cancellationToken) =>
            (await clear.HandleAsync(new ClearSignupRosterCommand(), cancellationToken)).ToHttp(removed => TypedResults.Ok(new ClearedRosterResponse(removed))));
        return endpoints;
    }
}
