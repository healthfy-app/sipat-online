namespace SipatOnline.Identity.Application.Signup;

/// <summary>How the saving of a request ended, and the account of who was let in at once.</summary>
public sealed record SignupEntry(SignupSaveOutcome Outcome, Guid? UserId);
