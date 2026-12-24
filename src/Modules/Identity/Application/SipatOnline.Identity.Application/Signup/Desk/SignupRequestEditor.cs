using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Registry;
using SipatOnline.Identity.Domain.Participants;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>Gives a request what it is put right to, when it may be: a coordinator only of their units. The login follows the registration.</summary>
public sealed class SignupRequestEditor(ICompanyPlaces places, ISignupCorrectionStore store, SignupFreeLogins freeLogins)
{
    public async Task<Result<SignupDeskRequest>> ApplyAsync(
        TenantId tenant,
        CompanyReach reach,
        SignupDeskRequest request,
        CorrectSignupCommand change,
        CancellationToken cancellationToken)
    {
        if (SignupName.Clean(change.Name) is not { } name) return SignupDeskErrors.Name;
        var number = ProfileText.RegistrationNumber(change.Registration);
        if (!number.IsSuccess) return SignupDeskErrors.Invalid("registration", number.Error.Message);
        if (await PlaceRefusalAsync(tenant, reach, change, request, cancellationToken) is { } misplaced) return misplaced;

        var corrected = request with { Name = name, NameKey = ProfileText.CatalogKey(name), UnitId = change.UnitId, SectorId = change.SectorId };
        if (number.Value.Value == request.Registration) return Result<SignupDeskRequest>.Success(corrected);
        var login = await LoginAsync(tenant, request.Id, name, number.Value.Value, cancellationToken);
        return login.Map(made => corrected with
        {
            Registration = number.Value.Value,
            Login = made.Value,
            NormalizedLogin = made.NormalizedValue,
            LoginGenerated = number.Value.Value is null
        });
    }

    /// <summary>A place that is not being changed is not checked again: it may have been put away meanwhile.</summary>
    private async Task<DomainError?> PlaceRefusalAsync(
        TenantId tenant, CompanyReach reach, CorrectSignupCommand change, SignupDeskRequest request, CancellationToken cancellationToken)
    {
        if (!reach.Covers(change.UnitId)) return SignupDeskErrors.NotYourUnit;
        if (change.UnitId is { } unit && unit != request.UnitId && !await places.UnitListedAsync(tenant, unit, cancellationToken)) return SignupDeskErrors.UnknownUnit;
        if (change.SectorId is { } sector && sector != request.SectorId
            && !await places.SectorOfferedAsync(tenant, SectorChoice.Units(reach, change.UnitId), sector, cancellationToken))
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
