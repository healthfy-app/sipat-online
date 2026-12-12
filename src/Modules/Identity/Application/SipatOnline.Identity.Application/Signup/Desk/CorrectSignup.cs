using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>Someone typed their registration or name wrong: corrected before letting them in. The login follows the registration.</summary>
public sealed class CorrectSignup(CompanyPeopleAccess people, ISignupCorrectionStore store, SignupFreeLogins freeLogins, SignupDeskHistory history)
    : IUseCase<CorrectSignupCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(CorrectSignupCommand command, CancellationToken cancellationToken)
    {
        var manager = await people.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<bool>.Failure(manager.Error);
        var (tenantId, reach, _) = manager.Value;
        var tenant = tenantId.Value;
        var request = await store.FindPendingAsync(tenant, reach.Narrow(PeopleScope.Everyone), command.Id, cancellationToken);
        if (request is null) return Fail(SignupDeskErrors.Decided);
        if (SignupName.Clean(command.Name) is not { } name) return Fail(SignupDeskErrors.Name);
        var number = ProfileText.RegistrationNumber(command.Registration);
        if (!number.IsSuccess) return Fail(SignupDeskErrors.Invalid("registration", number.Error.Message));
        if (!reach.Covers(command.UnitId)) return Fail(SignupDeskErrors.NotYourUnit);
        if (command.UnitId is { } unit && unit != request.UnitId && !await store.UnitIsActiveAsync(tenant, unit, cancellationToken)) return Fail(SignupDeskErrors.UnknownUnit);
        if (command.SectorId is { } sector && sector != request.SectorId && !await store.SectorAllowedAsync(tenant, command.UnitId, sector, reach.WholeCompany, cancellationToken))
            return Fail(reach.WholeCompany ? SignupDeskErrors.UnknownSector : SignupDeskErrors.SectorNotOfUnit);

        if (number.Value.Value != request.Registration)
        {
            if (number.Value.Value is { } changed)
            {
                var login = LoginIdentifier.Create(changed);
                if (!login.IsSuccess) return Fail(SignupDeskErrors.Invalid("registration", login.Error.Message));
                if (await store.RegistrationTakenAsync(tenant, command.Id, login.Value.NormalizedValue, changed, cancellationToken)) return Fail(SignupDeskErrors.RegistrationTaken);
                request = request with { Login = login.Value.Value, NormalizedLogin = login.Value.NormalizedValue, LoginGenerated = false };
            }
            else
            {
                var login = await freeLogins.ForAsync(tenant, name, cancellationToken);
                request = request with { Login = login.Value, NormalizedLogin = login.NormalizedValue, LoginGenerated = true };
            }

            request = request with { Registration = number.Value.Value };
        }

        request = request with { Name = name, NameKey = ProfileText.CatalogKey(name), UnitId = command.UnitId, SectorId = command.SectorId };
        await history.RequestAsync("signup.request.corrected", command.Id, cancellationToken);
        return await store.SaveAsync(request, cancellationToken) ? Result<bool>.Success(true) : Fail(SignupDeskErrors.RegistrationTaken);
    }

    private static Result<bool> Fail(DomainError error) => Result<bool>.Failure(error);
}
