namespace SipatOnline.Identity.Application.Passwords;

/// <summary>Who opened the link of the e-mail chooses the new password.</summary>
/// <param name="Key">The key the link carries.</param>
public sealed record ChooseNewPasswordCommand(Guid UserId, string? Key, string? NewPassword);
