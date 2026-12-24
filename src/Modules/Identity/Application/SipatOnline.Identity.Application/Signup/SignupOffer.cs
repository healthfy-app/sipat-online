using SipatOnline.Identity.Domain.Signup.Links;

namespace SipatOnline.Identity.Application.Signup;

/// <summary>The places a form offers, and the ones its link already says (<c>Unit</c>, <c>Sector</c>).</summary>
public sealed record SignupOffer(IReadOnlyList<SignupUnit> Units, SignupUnit? Unit, SignupPlace? Sector)
{
    /// <summary>
    /// The active units a person of this link may be of, each with its active sectors; only its own when the link has one, and
    /// none when it does not ask. One the company put away since is as if the link did not say it: the person says theirs.
    /// </summary>
    public static async Task<SignupOffer> OfAsync(ISignupDirectory directory, SignupLinkRecord link, CancellationToken cancellationToken)
    {
        if (!link.AskPlace) return new SignupOffer([], null, null);
        var units = await directory.UnitsAsync(link.TenantId, link.UnitId, cancellationToken);
        if (link.UnitId is null) return new SignupOffer(units, null, null);
        if (units.Count == 0) return new SignupOffer(await directory.UnitsAsync(link.TenantId, null, cancellationToken), null, null);
        return new SignupOffer(units, units[0], link.SectorId is { } sector ? await directory.SectorAsync(link.TenantId, sector, cancellationToken) : null);
    }
}
