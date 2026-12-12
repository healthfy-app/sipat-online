namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>
/// <c>Clean</c>: how many of all that match are on the HR list as they said, the ones "approve all" takes. Without a list
/// (<c>Listed</c>) there is nothing to check anyone against, and each one is looked at.
/// </summary>
public sealed record SignupQueue(IReadOnlyList<SignupWaiting> Items, int Total, int Clean, bool Listed);
