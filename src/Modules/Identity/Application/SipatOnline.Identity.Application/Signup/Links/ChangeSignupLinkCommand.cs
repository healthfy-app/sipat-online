namespace SipatOnline.Identity.Application.Signup.Links;

public sealed record ChangeSignupLinkCommand(Guid Id, SignupLinkSettings Settings);
