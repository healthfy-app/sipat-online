using SipatOnline.Identity.Domain.Signup;

namespace SipatOnline.Identity.Application.Signup;

/// <summary>The places a form offers.</summary>
public static class SignupUnits
{
    /// <summary>The active units a person of this link may be of, each with its active sectors; only its own when the link has one, and none when it does not ask.</summary>
    public static async Task<IReadOnlyList<SignupUnit>> UnitsForAsync(this ISignupDirectory directory, SignupLinkState link, CancellationToken cancellationToken) =>
        link.AskPlace ? await directory.UnitsAsync(link.TenantId, link.UnitId, cancellationToken) : [];
}
