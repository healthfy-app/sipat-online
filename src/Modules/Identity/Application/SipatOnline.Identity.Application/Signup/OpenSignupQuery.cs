namespace SipatOnline.Identity.Application.Signup;

/// <summary>The form of a link, by its key, or with <c>Door</c> the form of the login page.</summary>
public sealed record OpenSignupQuery(string? Key, bool Door);
