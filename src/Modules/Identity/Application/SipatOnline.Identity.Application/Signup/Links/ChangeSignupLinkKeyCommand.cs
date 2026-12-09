namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>The key the company writes for a link; empty, one is drawn.</summary>
public sealed record ChangeSignupLinkKeyCommand(Guid Id, string? Key);
