using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Signup;

namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>Gives a link what the company says it is, when it may be: a coordinator only of their units, and never to let people in by themselves.</summary>
public sealed class SignupLinkEditor(ISignupPlaceChecks places, SignupLimitOptions limits, TimeProvider clock)
{
    public async Task<Result<SignupLinkRecord>> ApplyAsync(SignupLinkRecord link, SignupLinkSettings change, CompanyReach reach, CancellationToken cancellationToken)
    {
        var tenant = link.TenantId;
        if (!reach.WholeCompany)
        {
            if (change.UnitId is null || !reach.Covers(change.UnitId)) return Fail(SignupLinkErrors.NotYourUnit);
            if (change.Instant || change.RosterOnly || change.Direct) return Fail(SignupLinkErrors.AdministratorOnly);
        }

        var name = string.Join(' ', (change.Name ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (name.Length is 0 or > SignupLinkLimits.MaximumNameLength) return Fail(SignupLinkErrors.Name);
        if (change.MaxPeople < 1 || change.MaxPeople > limits.PlacesOfLink) return Fail(SignupLinkErrors.Places(limits.PlacesOfLink));
        var now = clock.GetUtcNow();
        // a link whose date is not being changed may be closed, or renamed, after it
        if (change.ExpiresAt != link.ExpiresAt && (change.ExpiresAt <= now || change.ExpiresAt > now.AddDays(SignupLinkLimits.LongestLifeDays)))
            return Fail(SignupLinkErrors.Expires);
        if (change.UnitId is { } unit && !await places.UnitIsActiveAsync(tenant, unit, cancellationToken)) return Fail(SignupLinkErrors.UnknownUnit);
        if (change.SectorId is { } sector && (change.UnitId is not { } sectorUnit || !await places.SectorOfUnitAsync(tenant, sectorUnit, sector, cancellationToken)))
            return Fail(SignupLinkErrors.Sector);
        if (SignupLinkFields.TryReadAll(change.Registration, change.Email, change.Phone, change.Picture) is not { } fields) return Fail(SignupLinkErrors.Fields);
        // the list is checked by the registration: without asking for it nobody would be found there
        if ((change.RosterOnly || change.Instant) && !change.Direct && fields.Registration != SignupField.Required) return Fail(SignupLinkErrors.RosterNeedsLogin);

        return Result<SignupLinkRecord>.Success(link with
        {
            Name = name,
            MaxPeople = change.MaxPeople,
            ExpiresAt = change.ExpiresAt.ToUniversalTime(),
            UnitId = change.UnitId,
            SectorId = change.SectorId,
            Gate = SignupLinkFields.Gate(change.Direct, change.RosterOnly),
            Instant = change.Instant && !change.Direct,
            IsOpen = change.IsOpen,
            // who comes in by themselves signs in with the login they write
            Registration = change.Direct ? SignupField.Required : fields.Registration,
            Email = fields.Email,
            Phone = fields.Phone,
            Picture = fields.Picture
        });
    }

    private static Result<SignupLinkRecord> Fail(DomainError error) => Result<SignupLinkRecord>.Failure(error);
}
