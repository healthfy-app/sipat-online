namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>What became of the people someone decided to let in: the requests of who is in, and who stays waiting.</summary>
public sealed record SignupApproved(IReadOnlyList<Guid> RequestIds, IReadOnlyList<SignupLeftOut> Left);
