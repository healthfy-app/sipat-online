namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>Who could not be let in, and why (the registration went to someone else meanwhile).</summary>
public sealed record SignupLeftOut(Guid Id, string Name, string Reason);
