namespace SipatOnline.Identity.Application.Signup;

/// <summary>How the request of the device that drew this receipt stands.</summary>
public sealed record GetSignupStatusQuery(string? Receipt);
