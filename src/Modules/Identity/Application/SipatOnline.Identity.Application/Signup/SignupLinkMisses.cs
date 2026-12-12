namespace SipatOnline.Identity.Application.Signup;

/// <summary>How many missed the HR list by a link, and how many people the link takes.</summary>
public sealed record SignupLinkMisses(int Misses, int MaxPeople);
