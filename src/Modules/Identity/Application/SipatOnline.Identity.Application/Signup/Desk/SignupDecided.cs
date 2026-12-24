namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>What became of the people someone decided about: the requests decided, and who stays waiting, with the reason.</summary>
public sealed record SignupDecided(IReadOnlyList<Guid> RequestIds, IReadOnlyList<SignupLeftOut> Left);
