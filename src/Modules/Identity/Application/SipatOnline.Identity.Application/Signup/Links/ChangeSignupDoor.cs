using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Domain.Signup.Links;

namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>
/// The operation, inside a company, opens or closes the door of its login page and says what it asks. The company's
/// administration sees how the door is and decides who waits by it, and changes nothing of it. Nobody who is waiting leaves.
/// </summary>
public sealed class ChangeSignupDoor(
    CompanyPeopleAccess people,
    ISignupLinkStore links,
    AuditedChange audited,
    AuditLines lines,
    ISignupDeskQueries desk,
    TimeProvider clock) : IUseCase<ChangeSignupDoorCommand, SignupDoorView>
{
    public async Task<Result<SignupDoorView>> HandleAsync(ChangeSignupDoorCommand command, CancellationToken cancellationToken)
    {
        var manager = await people.AdministratorAsync(cancellationToken);
        if (!manager.IsSuccess) return manager.Error;
        if (manager.Value.Reach.Level != CompanyLevel.Operation) return SignupLinkErrors.DoorOfTheOperation;
        var tenant = manager.Value.Tenant;
        var change = command.Settings;
        if (SignupLinkFields.TryReadAll(change.Registration, change.Email, change.Phone, change.Picture) is not { } fields) return SignupLinkErrors.Fields;
        if (change.RosterOnly && fields.Registration != SignupField.Required) return SignupLinkErrors.RosterNeedsLogin;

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
        var saved = await audited.RunAsync(
            token => links.UpdateAsync(door, token),
            _ => lines.SignupLink(tenant, SignupAuditActions.DoorChanged, door.Id),
            cancellationToken);
        if (!saved.IsSuccess) return saved.Error;
        return Result<SignupDoorView>.Success(SignupLinkViews.Door(door, await desk.WaitingAsync(door.Id, cancellationToken),
            await desk.MaxPeopleAsync(tenant, cancellationToken)));
    }
}
