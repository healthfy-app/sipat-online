namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>
/// The name, the logo and the color are the ones the company's portal shows on its plan: the badge and the poster are of it
/// also when who looks is the operation. A coordinator has the links and the waiting of their units; the HR list, how many the company has and the
/// door of the login page are the company's, and come empty to them (<c>Door</c>, <c>MaxPeople</c> null).
/// </summary>
public sealed record SignupDesk(string CompanyKey, string CompanyName, string? LogoReference, string PrimaryColor, IReadOnlyList<SignupLinkView> Links, int Waiting,
    int RosterTotal, int RosterClaimed, int People, int? MaxPeople, SignupDoorView? Door);
