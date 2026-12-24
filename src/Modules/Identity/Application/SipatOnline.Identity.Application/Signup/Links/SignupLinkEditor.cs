using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Registry;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Domain.Signup.Links;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>Gives a link what the company says it is, when it may be: a coordinator only of their units, and never to let people in by themselves.</summary>
public sealed class SignupLinkEditor(ICompanyPlaces places, SignupLimitOptions limits, TimeProvider clock)
{
    public async Task<Result<SignupLinkRecord>> ApplyAsync(SignupLinkRecord link, SignupLinkSettings change, CompanyReach reach, CancellationToken cancellationToken)
    {
        var name = ProfileText.Tidy(change.Name);
        var refusal = OutOfReach(change, reach) ?? OutOfLimits(link, change, name) ?? await NotAPlaceAsync(link, change, cancellationToken);
        if (refusal is not null) return refusal;
        if (SignupLinkFields.TryReadAll(change.Registration, change.Email, change.Phone, change.Picture) is not { } fields) return SignupLinkErrors.Fields;
        // the list is checked by the registration: without asking for it nobody would be found there
        if ((change.RosterOnly || change.Instant) && !change.Direct && fields.Registration != SignupField.Required) return SignupLinkErrors.RosterNeedsLogin;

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

    /// <summary>What a coordinator may not ask of a link.</summary>
    private static DomainError? OutOfReach(SignupLinkSettings change, CompanyReach reach)
    {
        if (reach.WholeCompany) return null;
        if (change.UnitId is null || !reach.Covers(change.UnitId)) return SignupLinkErrors.NotYourUnit;
        return change.Instant || change.RosterOnly || change.Direct ? SignupLinkErrors.AdministratorOnly : null;
    }

    private DomainError? OutOfLimits(SignupLinkRecord link, SignupLinkSettings change, string name)
    {
        if (name.Length is 0 or > SignupLinkLimits.MaximumNameLength) return SignupLinkErrors.Name;
        if (change.MaxPeople < 1 || change.MaxPeople > limits.PlacesOfLink) return SignupLinkErrors.Places(limits.PlacesOfLink);
        // a link whose date is not being changed may be closed, or renamed, after it
        if (change.ExpiresAt == link.ExpiresAt) return null;
        var now = clock.GetUtcNow();
        return change.ExpiresAt <= now || change.ExpiresAt > now.AddDays(SignupLinkLimits.LongestLifeDays) ? SignupLinkErrors.Expires : null;
    }

    /// <summary>
    /// Whether the unit is not one the company uses, or the sector is not of that unit. A link that keeps its place may be
    /// closed, or renamed, after the company put the place away.
    /// </summary>
    private async Task<DomainError?> NotAPlaceAsync(SignupLinkRecord link, SignupLinkSettings change, CancellationToken cancellationToken)
    {
        if ((change.UnitId, change.SectorId) == (link.UnitId, link.SectorId)) return null;
        if (change.UnitId is { } unit && !await places.UnitListedAsync(link.TenantId, unit, cancellationToken)) return SignupLinkErrors.UnknownUnit;
        if (change.SectorId is not { } sector) return null;
        return change.UnitId is { } itsUnit && await places.SectorOfferedAsync(link.TenantId, [itsUnit], sector, cancellationToken) ? null : SignupLinkErrors.Sector;
    }
}
