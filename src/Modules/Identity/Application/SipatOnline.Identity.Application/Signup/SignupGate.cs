namespace SipatOnline.Identity.Application.Signup;

/// <summary>
/// Who may ask to come in by a link: anyone who has it (<see cref="Approval"/>), or only who is on the HR list
/// (<see cref="RosterOnly"/>). Asking is not coming in: see the link's <c>Instant</c>.
/// </summary>
public enum SignupGate
{
    Approval = 0,
    RosterOnly = 1,

    /// <summary>Whoever has the link (or opens the login page, for its door) is in at once, with the name, login and password they give: nobody looks. Only the company's administration sets it.</summary>
    Direct = 2
}
