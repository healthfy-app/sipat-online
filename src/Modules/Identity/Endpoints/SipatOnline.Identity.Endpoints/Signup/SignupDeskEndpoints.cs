using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Identity.Application.Signup.Desk;

namespace SipatOnline.Identity.Endpoints.Signup;

/// <summary>Who waits to be let in, for the administration of the company (or the operation inside it) to decide.</summary>
public static class SignupDeskEndpoints
{
    public static IEndpointRouteBuilder MapSignupDeskEndpoints(this IEndpointRouteBuilder endpoints)
    {
        // beside the public part, and not under /api/admin, because an <img> cannot send which company the operation is in
        endpoints.MapGroup("/api/signup").WithTags("Signup").MapGet("/pictures/{id:guid}", async (Guid id, HttpContext context,
            IUseCase<GetSignupPictureQuery, byte[]> pictures, CancellationToken cancellationToken) =>
            (await pictures.HandleAsync(new GetSignupPictureQuery(id), cancellationToken)).ToHttp(picture =>
            {
                context.Response.Headers.XContentTypeOptions = "nosniff";
                context.Response.Headers.CacheControl = "private, no-store";
                // never part of another site's page, and nothing inside it runs even when opened by itself
                context.Response.Headers["Cross-Origin-Resource-Policy"] = "same-origin";
                context.Response.Headers.ContentSecurityPolicy = "default-src 'none'; sandbox";
                return TypedResults.File(picture, "image/jpeg");
            })).HandsOver("image/jpeg").RequireAuthorization("ManageUnits");

        var admin = endpoints.MapGroup("/api/admin/signup").RequireAuthorization("ManageUnits").WithTags("Signup administration");
        admin.MapGet("/waiting", async (IUseCase<GetSignupPulseQuery, SignupPulse> pulse, CancellationToken cancellationToken) =>
            (await pulse.HandleAsync(new GetSignupPulseQuery(), cancellationToken)).ToHttp(value => TypedResults.Ok(value)));
        admin.MapGet("/requests", async (Guid? unitId, bool? unplaced, Guid? linkId, string? q, int? offset, IUseCase<ListSignupRequestsQuery, SignupQueue> list,
                CancellationToken cancellationToken) =>
            (await list.HandleAsync(new ListSignupRequestsQuery(PeopleScope.Asked(unitId, unplaced), linkId, q, offset ?? 0), cancellationToken))
            .ToHttp(queue => TypedResults.Ok(SignupQueueResponse.Of(queue))));
        admin.MapGet("/requests/clean", async (Guid? unitId, bool? unplaced, Guid? linkId, IUseCase<ListCleanSignupsQuery, IReadOnlyList<Guid>> clean,
                CancellationToken cancellationToken) =>
            (await clean.HandleAsync(new ListCleanSignupsQuery(PeopleScope.Asked(unitId, unplaced), linkId), cancellationToken)).ToHttp(ids => TypedResults.Ok(new CleanSignupsResponse(ids))));
        admin.MapPost("/requests/approve", async (SignupDecisionRequest decision, IUseCase<ApproveSignupsCommand, SignupOutcome> approve, CancellationToken cancellationToken) =>
            (await approve.HandleAsync(new ApproveSignupsCommand(decision.Ids, decision.WithoutPicture), cancellationToken)).ToHttp(value => TypedResults.Ok(value)));
        admin.MapPost("/requests/refuse", async (SignupDecisionRequest decision, IUseCase<RefuseSignupsCommand, SignupOutcome> refuse, CancellationToken cancellationToken) =>
            (await refuse.HandleAsync(new RefuseSignupsCommand(decision.Ids), cancellationToken)).ToHttp(value => TypedResults.Ok(value)));
        // "não é da minha unidade": it stays with the administration only
        admin.MapPost("/requests/not-mine", async (SignupDecisionRequest decision, IUseCase<UnplaceSignupsCommand, SignupOutcome> unplace, CancellationToken cancellationToken) =>
            (await unplace.HandleAsync(new UnplaceSignupsCommand(decision.Ids), cancellationToken)).ToHttp(value => TypedResults.Ok(value)));
        admin.MapPut("/requests/{id:guid}", async (Guid id, SignupCorrectionRequest correction, IUseCase<CorrectSignupCommand, Done> correct,
                CancellationToken cancellationToken) =>
            (await correct.HandleAsync(new CorrectSignupCommand(id, correction.Name, correction.Registration, correction.UnitId, correction.SectorId), cancellationToken))
            .ToHttp(_ => TypedResults.NoContent()));
        return endpoints;
    }
}
