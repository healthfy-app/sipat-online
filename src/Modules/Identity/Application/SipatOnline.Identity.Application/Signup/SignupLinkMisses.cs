using SipatOnline.Identity.Domain.Signup;

namespace SipatOnline.Identity.Application.Signup;

/// <summary>How many missed the HR list by a link, and how many people the link takes.</summary>
public sealed record SignupLinkMisses(int Misses, int MaxPeople)
{
    /// <summary>So many missed that the list no longer lets anyone in by itself there.</summary>
    public bool Guarded => SignupGuard.IsGuarded(Misses, MaxPeople);
}
