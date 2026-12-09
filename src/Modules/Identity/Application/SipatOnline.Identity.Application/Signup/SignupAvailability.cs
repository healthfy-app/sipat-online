namespace SipatOnline.Identity.Application.Signup;

/// <summary>What the login page offers: some way to sign up (<c>Available</c>), without a key (<c>Door</c>) or with the key of a link (<c>Links</c>).</summary>
public sealed record SignupAvailability(bool Door, bool Links)
{
    public bool Available => Door || Links;
}
