using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>Someone typed their registration or name wrong: corrected before letting them in. The login follows the registration.</summary>
public sealed class CorrectSignup(
    CompanyPeopleAccess people,
    ISignupDecisionStore decisions,
    ISignupCorrectionStore store,
    SignupFreeLogins freeLogins,
    AuditedChange audited,
    AuditLines lines) : IUseCase<CorrectSignupCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(CorrectSignupCommand command, CancellationToken cancellationToken)
    {
        var manager = await people.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return manager.Error;
        return await audited.RunAsync(
            token => CorrectAsync(manager.Value, command, token),
            _ => lines.SignupRequest(SignupAuditActions.Corrected, command.Id),
            cancellationToken);
    }

    private async Task<Result<Done>> CorrectAsync(CompanyManager manager, CorrectSignupCommand command, CancellationToken cancellationToken)
    {
        var (tenant, reach, _) = manager;
        // held until it is saved: who decides about it at the same moment waits, and nothing is written in one already decided
        if (await decisions.HoldAsync(tenant, reach.Narrow(PeopleScope.Everyone), [command.Id], cancellationToken) is not [var request])
            return SignupDeskErrors.Decided;
        if (SignupName.Clean(command.Name) is not { } name) return SignupDeskErrors.Name;
        var number = ProfileText.RegistrationNumber(command.Registration);
        if (!number.IsSuccess) return SignupDeskErrors.Invalid("registration", number.Error.Message);
        if (await PlaceRefusalAsync(tenant, reach, command, request, cancellationToken) is { } misplaced) return misplaced;

        var corrected = request with { Name = name, NameKey = ProfileText.CatalogKey(name), UnitId = command.UnitId, SectorId = command.SectorId };
        if (number.Value.Value != request.Registration)
        {
            var login = await LoginAsync(tenant, command.Id, name, number.Value.Value, cancellationToken);
            if (!login.IsSuccess) return login.Error;
            corrected = corrected with
            {
                Registration = number.Value.Value,
                Login = login.Value.Value,
                NormalizedLogin = login.Value.NormalizedValue,
                LoginGenerated = number.Value.Value is null
            };
        }

        return await store.SaveAsync(tenant, corrected, cancellationToken) ? Done.Success : SignupDeskErrors.RegistrationTaken;
    }

    /// <summary>A place that is not being changed is not checked again: it may have been put away meanwhile.</summary>
    private async Task<DomainError?> PlaceRefusalAsync(
        TenantId tenant, CompanyReach reach, CorrectSignupCommand command, SignupDeskRequest request, CancellationToken cancellationToken)
    {
        if (!reach.Covers(command.UnitId)) return SignupDeskErrors.NotYourUnit;
        if (command.UnitId is { } unit && unit != request.UnitId && !await store.UnitIsActiveAsync(tenant, unit, cancellationToken)) return SignupDeskErrors.UnknownUnit;
        if (command.SectorId is { } sector && sector != request.SectorId
            && !await store.SectorAllowedAsync(tenant, command.UnitId, sector, reach.WholeCompany, cancellationToken))
            return reach.WholeCompany ? SignupDeskErrors.UnknownSector : SignupDeskErrors.SectorNotOfUnit;
        return null;
    }

    /// <summary>The login of the new registration, or one made from the name when it was taken out.</summary>
    private async Task<Result<LoginIdentifier>> LoginAsync(TenantId tenant, Guid requestId, string name, string? registration, CancellationToken cancellationToken)
    {
        if (registration is null) return Result<LoginIdentifier>.Success(await freeLogins.ForAsync(tenant, name, [], cancellationToken));
        var login = LoginIdentifier.Create(registration);
        if (!login.IsSuccess) return SignupDeskErrors.Invalid("registration", login.Error.Message);
        return await store.RegistrationTakenAsync(tenant, requestId, login.Value.NormalizedValue, registration, cancellationToken)
            ? SignupDeskErrors.RegistrationTaken
            : login;
    }
}
