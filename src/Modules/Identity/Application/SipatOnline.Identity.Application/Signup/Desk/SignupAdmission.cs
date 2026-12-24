namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>Someone let in: the request they made, and the account it becomes.</summary>
public sealed record SignupAdmission(Guid RequestId, NewSignupAccount Account);
