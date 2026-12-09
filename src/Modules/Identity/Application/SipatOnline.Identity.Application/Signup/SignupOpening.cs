namespace SipatOnline.Identity.Application.Signup;

/// <summary>What the page of a link shows. A fixed unit comes alone in <c>Units</c>, with its sectors when the sector is not fixed too.</summary>
public sealed record SignupOpening(string Company, SignupPlace? Unit, SignupPlace? Sector, IReadOnlyList<SignupUnit> Units,
    string Registration, string Email, string Phone, string Picture, bool RosterOnly);
