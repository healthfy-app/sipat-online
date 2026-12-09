namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>How many wait by one link; <c>LinkId</c> null for who came by none.</summary>
public sealed record SignupLinkWaiting(Guid? LinkId, int Count);
