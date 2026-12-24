using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Application.Signup;

/// <summary>The participant's account of who the signup lets in, at once or at the desk, with the password they chose and the picture they sent.</summary>
public sealed record NewSignupAccount(NewParticipant Person, string PasswordHash, byte[]? Picture);
