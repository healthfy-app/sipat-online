namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary><c>Direct</c>: who signs up by the login page is in at once, without anyone looking.</summary>
public sealed record SignupDoorSettings(bool IsOpen, bool RosterOnly, bool AskPlace, string? Registration, string? Email, string? Phone, string? Picture, bool Direct = false);
