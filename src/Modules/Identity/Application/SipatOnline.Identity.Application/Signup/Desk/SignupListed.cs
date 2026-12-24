namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>Someone waiting whom the HR list has by their registration, with the name it has for them.</summary>
public sealed record SignupListed(Guid Id, string Name, string NameKey, string ListName);
