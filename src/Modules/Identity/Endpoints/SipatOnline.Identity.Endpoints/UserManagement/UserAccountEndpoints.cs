using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Application.Credentials;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Endpoints.UserManagement;

/// <summary>
/// The accounts of the company: the list, a new account, its name, access, login and password, who administrates the
/// company, and taking people out of it.
/// </summary>
public static class UserAccountEndpoints
{
    public static IEndpointRouteBuilder MapUserAccountEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/admin/users")
            .WithTags("User management")
            .RequireAuthorization("ManageUnits");

        MapParticipants(endpoints);
        MapAccounts(group);
        MapAdministrators(group);
        MapDeletion(group);
        return endpoints;
    }

    /// <summary>The people of the company, a page at a time.</summary>
    private static void MapParticipants(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/api/admin/users/participants", async (
                int? offset,
                int? limit,
                Guid? unitId,
                bool? unplaced,
                IUseCase<ListParticipantsRequest, Page<Participant>> listParticipants,
                CancellationToken cancellationToken) =>
            (await listParticipants.HandleAsync(
                    new ListParticipantsRequest(offset ?? 0, limit ?? 50, unitId, unplaced ?? false),
                    cancellationToken))
                .ToHttp(page => Results.Ok(new UserListResponse(
                    page.Offset,
                    page.Limit,
                    page.TotalCount,
                    page.Items.Select(item => ToResponse(item.User) with { Level = item.Level, Power = item.Power }).ToArray()))))
            .RequireAuthorization("ManageUnits")
            .WithName("ListParticipants");

    /// <summary>A new account, and what is changed in one: its name, its access, its login and its password.</summary>
    private static void MapAccounts(RouteGroupBuilder group)
    {
        group.MapPost("/", async (
                ProvisionUserRequest request,
                IUseCase<ProvisionUserRequest, User> provisionUser,
                CancellationToken cancellationToken) =>
            (await provisionUser.HandleAsync(request, cancellationToken))
                .ToHttp(user => Results.Created($"/api/admin/users/{user.Id.Value:D}", ToResponse(user))))
            .RequireAuthorization("ManageCompany")
            .WithName("ProvisionUser");

        group.MapPut("/{userId:guid}/display-name", async (
                Guid userId,
                ChangeDisplayNameRequest request,
                IUseCase<RenameUserCommand, User> renameUser,
                CancellationToken cancellationToken) =>
            (await renameUser.HandleAsync(new RenameUserCommand(userId, request.DisplayName), cancellationToken))
                .ToHttp(user => Results.Ok(ToResponse(user))))
            .WithName("RenameUser");

        group.MapPut("/{userId:guid}/status", async (
                Guid userId,
                ChangeUserStatusRequest request,
                IUseCase<ChangeUserStatusCommand, User> changeStatus,
                CancellationToken cancellationToken) =>
            (await changeStatus.HandleAsync(new ChangeUserStatusCommand(userId, request.IsActive), cancellationToken))
                .ToHttp(user => Results.Ok(ToResponse(user))))
            .WithName("ChangeUserStatus");

        group.MapPut("/{userId:guid}/login", async (
                Guid userId,
                ChangeLoginRequest request,
                IUseCase<ChangeEmployeeLoginCommand, string> changeLogin,
                CancellationToken cancellationToken) =>
            (await changeLogin.HandleAsync(new ChangeEmployeeLoginCommand(userId, request.LoginIdentifier), cancellationToken))
                .ToHttp(login => Results.Ok(new { loginIdentifier = login })))
            .WithName("ChangeEmployeeLogin");

        group.MapPut("/{userId:guid}/password", async (
                Guid userId,
                ResetPasswordRequest request,
                IUseCase<ResetEmployeePasswordCommand, Done> resetPassword,
                CancellationToken cancellationToken) =>
            (await resetPassword.HandleAsync(new ResetEmployeePasswordCommand(userId, request.NewPassword), cancellationToken))
                .ToHttp(_ => Results.NoContent()))
            .WithName("ResetEmployeePassword");
    }

    /// <summary>A collaborator starts (or stops) administrating the company, with the same account.</summary>
    private static void MapAdministrators(RouteGroupBuilder group)
    {
        group.MapPut("/{userId:guid}/administrator", async (
                Guid userId,
                IUseCase<PromoteToAdministratorCommand, Done> promote,
                CancellationToken cancellationToken) =>
            (await promote.HandleAsync(new PromoteToAdministratorCommand(userId), cancellationToken))
                .ToHttp(_ => Results.NoContent()))
            .RequireAuthorization("ManageCompany")
            .WithName("PromoteToAdministrator");

        group.MapDelete("/{userId:guid}/administrator", async (
                Guid userId,
                IUseCase<RemoveAdministratorCommand, Done> removeAdministrator,
                CancellationToken cancellationToken) =>
            (await removeAdministrator.HandleAsync(new RemoveAdministratorCommand(userId), cancellationToken))
                .ToHttp(_ => Results.NoContent()))
            .RequireAuthorization("ManageCompany")
            .WithName("RemoveAdministrator");
    }

    /// <summary>Takes the access away, erasing nothing; who cannot be taken out comes back with the reason.</summary>
    private static void MapDeletion(RouteGroupBuilder group) =>
        group.MapPost("/delete", async (
                DeleteUsersRequest request,
                IUseCase<DeleteUsersCommand, DeletedAccounts> deleteUsers,
                CancellationToken cancellationToken) =>
            (await deleteUsers.HandleAsync(new DeleteUsersCommand(request.UserIds), cancellationToken))
                .ToHttp(deleted => Results.Ok(deleted)))
            .WithName("DeleteUsers");

    private static UserResponse ToResponse(User user) =>
        new(user.Id.Value, user.LoginIdentifier.Value, user.DisplayName.Value, user.IsActive);
}
