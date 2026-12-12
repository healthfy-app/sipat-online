namespace SipatOnline.Identity.Endpoints.Signup;

/// <summary>The key of a link, or the door of the login page. The key travels in the body, never in the address of a request, so it is in no log.</summary>
public sealed record SignupOpenRequest(string? Key, bool Door = false);
