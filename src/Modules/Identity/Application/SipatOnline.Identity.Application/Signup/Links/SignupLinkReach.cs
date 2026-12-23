using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Domain.Signup;

namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>Which links someone who administers part of a company has.</summary>
public static class SignupLinkReach
{
    /// <summary>A coordinator's: of a unit they reach, and that lets nobody in by itself.</summary>
    public static bool IsTheirs(CompanyReach reach, SignupLinkRecord link) =>
        reach.WholeCompany || (reach.Covers(link.UnitId) && !link.Instant && link.Gate == SignupGate.Approval);
}
