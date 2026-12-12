namespace SipatOnline.Identity.Application.Signup.Desk;

public sealed record SignupOutcome(int Done, IReadOnlyList<SignupLeftOut> Left);
