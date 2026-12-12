using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Application.People;

namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>The company opens or closes its door at the login page, and says what it asks. Nobody who is waiting by it leaves.</summary>
public sealed class ChangeSignupDoor(CompanyPeopleAccess people, ISignupLinkStore links, SignupLinkHistory history, ISignupDeskQueries desk, TimeProvider clock)
    : IUseCase<ChangeSignupDoorCommand, SignupDoorView>
{
    public async Task<Result<SignupDoorView>> HandleAsync(ChangeSignupDoorCommand command, CancellationToken cancellationToken)
    {
        var administrator = await people.AdministratorAsync(cancellationToken);
        if (!administrator.IsSuccess) return Result<SignupDoorView>.Failure(administrator.Error);
        var tenant = administrator.Value.Tenant.Value;
        var change = command.Settings;
        if (SignupLinkFields.TryReadAll(change.Registration, change.Email, change.Phone, change.Picture) is not { } fields)
            return Result<SignupDoorView>.Failure(SignupLinkErrors.Fields);
        if (change.RosterOnly && fields.Registration != SignupField.Required) return Result<SignupDoorView>.Failure(SignupLinkErrors.RosterNeedsLogin);

        var door = await links.KeptDoorAsync(tenant, clock.GetUtcNow(), cancellationToken) with
        {
            IsOpen = change.IsOpen,
            Gate = SignupLinkFields.Gate(change.Direct, change.RosterOnly),
            AskPlace = change.AskPlace,
            Registration = fields.Registration,
            Email = fields.Email,
            Phone = fields.Phone,
            Picture = fields.Picture
        };
        await history.WriteAsync(door.Id, "signup.door.changed", cancellationToken);
        await links.SaveAsync(door, cancellationToken);
        return Result<SignupDoorView>.Success(SignupLinkViews.Door(door, await desk.WaitingAsync(door.Id, cancellationToken),
            await desk.MaxPeopleAsync(tenant, cancellationToken)));
    }
}
