namespace SipatOnline.Identity.Application.Signup;

/// <summary>
/// How many may give a name and a registration that are not together on the HR list, by one link, before the list stops
/// letting anyone in by itself there: enough for the slips of who really works there, few enough for nobody to guess
/// their way in. Someone of the company looking at the requests lets the list work again.
/// </summary>
public static class SignupGuard
{
    public static int MissLimit(int maxPeople) => Math.Clamp(maxPeople / 4, 40, 200);

    public static bool IsGuarded(SignupLinkMisses link) => link.Misses >= MissLimit(link.MaxPeople);
}
