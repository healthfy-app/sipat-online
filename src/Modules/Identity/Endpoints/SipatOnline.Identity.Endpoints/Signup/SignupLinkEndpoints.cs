using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Identity.Application.Signup.Links;

namespace SipatOnline.Identity.Endpoints.Signup;

/// <summary>The desk of the signup and the ways in a company hands out: its links and the door of its login page.</summary>
public static class SignupLinkEndpoints
{
    public static IEndpointRouteBuilder MapSignupLinkEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var admin = endpoints.MapGroup("/api/admin/signup").RequireAuthorization("ManageUnits").WithTags("Signup administration");
        admin.MapGet("", async (IUseCase<GetSignupDeskQuery, SignupDesk> desk, CancellationToken cancellationToken) =>
            (await desk.HandleAsync(new GetSignupDeskQuery(), cancellationToken)).ToHttp(value => TypedResults.Ok(value)));

        // who took the places of a link, for who administers the whole company
        admin.MapGet("/links/{id:guid}/people", async (Guid id, [AsParameters] ListRequest list, IUseCase<ListSignupLinkPeopleQuery, Page<SignupLinkPerson>> people,
                CancellationToken cancellationToken) =>
                (await people.HandleAsync(new ListSignupLinkPeopleQuery(id, list.Asked()), cancellationToken)).ToHttp(value => TypedResults.Ok(value)))
            .RequireAuthorization("ManageCompany");

        admin.MapPost("/links", async (SignupLinkSettings change, IUseCase<CreateSignupLinkCommand, SignupLinkView> create, CancellationToken cancellationToken) =>
            (await create.HandleAsync(new CreateSignupLinkCommand(change), cancellationToken)).ToHttp(value => TypedResults.Ok(value)));
        admin.MapPut("/links/{id:guid}", async (Guid id, SignupLinkSettings change, IUseCase<ChangeSignupLinkCommand, SignupLinkView> update,
                CancellationToken cancellationToken) =>
            (await update.HandleAsync(new ChangeSignupLinkCommand(id, change), cancellationToken)).ToHttp(value => TypedResults.Ok(value)));
        admin.MapPost("/links/{id:guid}/key", async (Guid id, SignupKeyRequest? change, IUseCase<ChangeSignupLinkKeyCommand, SignupLinkView> rekey,
                CancellationToken cancellationToken) =>
            (await rekey.HandleAsync(new ChangeSignupLinkKeyCommand(id, change?.Key), cancellationToken)).ToHttp(value => TypedResults.Ok(value)));
        admin.MapPost("/links/{id:guid}/trust", async (Guid id, IUseCase<TrustSignupLinkCommand, SignupLinkView> trust, CancellationToken cancellationToken) =>
            (await trust.HandleAsync(new TrustSignupLinkCommand(id), cancellationToken)).ToHttp(value => TypedResults.Ok(value)));
        admin.MapDelete("/links/{id:guid}", async (Guid id, IUseCase<RemoveSignupLinkCommand, Done> remove, CancellationToken cancellationToken) =>
            (await remove.HandleAsync(new RemoveSignupLinkCommand(id), cancellationToken)).ToHttp(_ => TypedResults.NoContent()));

        // the door of the login page: there is one, and it is only opened, closed, and told what to ask, by the operation
        admin.MapPut("/door", async (SignupDoorSettings change, IUseCase<ChangeSignupDoorCommand, SignupDoorView> door, CancellationToken cancellationToken) =>
                (await door.HandleAsync(new ChangeSignupDoorCommand(change), cancellationToken)).ToHttp(value => TypedResults.Ok(value)))
            .RequireAuthorization("ManageCompany");
        return endpoints;
    }
}
