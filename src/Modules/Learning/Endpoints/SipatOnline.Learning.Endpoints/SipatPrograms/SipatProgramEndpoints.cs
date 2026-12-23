using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.SipatPrograms;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Endpoints.SipatPrograms;

/// <summary>The ready programs of the operation: days with their videos and games, to be given to a company whole.</summary>
public static class SipatProgramEndpoints
{
    public static IEndpointRouteBuilder MapSipatProgramEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var catalog = endpoints.MapGroup("/api/platform/catalog")
            .WithTags("Platform course catalog")
            .RequireAuthorization("ManagePlatform");

        catalog.MapGet("/programs", async (
            IUseCase<ListSipatProgramsQuery, IReadOnlyList<SipatProgram>> list, CancellationToken cancellationToken) =>
            (await list.HandleAsync(new ListSipatProgramsQuery(), cancellationToken))
                .ToHttp(programs => Results.Ok(programs.Select(ProgramResponse.From).ToArray())))
            .WithName("ListSipatPrograms");

        catalog.MapPost("/programs", async (
            SaveProgramRequest request, IUseCase<CreateSipatProgramCommand, SipatProgram> create, CancellationToken cancellationToken) =>
            (await create.HandleAsync(new CreateSipatProgramCommand(request.ToDraft()), cancellationToken))
                .ToHttp(program => Results.Created($"/api/platform/catalog/programs/{program.Id:D}", ProgramResponse.From(program))))
            .WithName("CreateSipatProgram");

        catalog.MapPut("/programs/{programId:guid}", async (
            Guid programId, SaveProgramRequest request, IUseCase<UpdateSipatProgramCommand, SipatProgram> update,
            CancellationToken cancellationToken) =>
            (await update.HandleAsync(new UpdateSipatProgramCommand(programId, request.ToDraft()), cancellationToken))
                .ToHttp(program => Results.Ok(ProgramResponse.From(program))))
            .WithName("UpdateSipatProgram");

        catalog.MapDelete("/programs/{programId:guid}", async (
            Guid programId, IUseCase<DeleteSipatProgramCommand, Done> delete, CancellationToken cancellationToken) =>
            (await delete.HandleAsync(new DeleteSipatProgramCommand(programId), cancellationToken)).ToHttp(_ => Results.NoContent()))
            .WithName("DeleteSipatProgram");

        return endpoints;
    }
}
