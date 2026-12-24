using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Identity.Application.Participants;

namespace SipatOnline.Identity.Endpoints.Participants;

/// <summary>
/// The participants' records as who administers the company, or a unit of it, keeps them: the registration, contact,
/// unit and sector of one person, or many people put in a unit or a sector at once.
/// </summary>
public static class ParticipantProfileEndpoints
{
    public static IEndpointRouteBuilder MapParticipantProfileEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/admin/users")
            .WithTags("User management")
            .RequireAuthorization("ManageUnits");

        group.MapGet("/participants/profiles", async (
                Guid? unitId,
                bool? unplaced,
                IUseCase<ListParticipantProfilesQuery, IReadOnlyList<ParticipantProfile>> listProfiles,
                CancellationToken cancellationToken) =>
            (await listProfiles.HandleAsync(new ListParticipantProfilesQuery(unitId, unplaced), cancellationToken))
                .ToHttp(profiles => TypedResults.Ok(profiles)))
            .WithName("ListParticipantProfiles");

        group.MapPut("/{userId:guid}/profile", async (
                Guid userId,
                ChangeProfileRequest request,
                IUseCase<ChangeParticipantProfileCommand, ParticipantProfile> changeProfile,
                CancellationToken cancellationToken) =>
            (await changeProfile.HandleAsync(
                    new ChangeParticipantProfileCommand(userId, request.RegistrationNumber, request.Email, request.Phone, request.UnitId, request.SectorId),
                    cancellationToken))
                .ToHttp(profile => TypedResults.Ok(profile)))
            .WithName("ChangeParticipantProfile");

        group.MapPut("/placement", async (
                ChangePlacementRequest request,
                IUseCase<ChangeParticipantsPlacementCommand, PlacementResult> changePlacement,
                CancellationToken cancellationToken) =>
            (await changePlacement.HandleAsync(
                    new ChangeParticipantsPlacementCommand(request.UserIds, request.Field, request.ValueId),
                    cancellationToken))
                .ToHttp(placement => TypedResults.Ok(placement)))
            .WithName("ChangeParticipantsPlacement");

        return endpoints;
    }
}
