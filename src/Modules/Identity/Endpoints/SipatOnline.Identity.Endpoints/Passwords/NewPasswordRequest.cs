namespace SipatOnline.Identity.Endpoints.Passwords;

/// <param name="Key">The key the link of the e-mail carries.</param>
public sealed record NewPasswordRequest(Guid UserId, string? Key, string? NewPassword);
