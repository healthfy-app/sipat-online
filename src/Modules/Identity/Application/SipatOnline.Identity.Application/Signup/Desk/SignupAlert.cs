namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>What does not match about someone waiting, and the name the HR list has for them when it is another one.</summary>
public sealed record SignupAlert(IReadOnlyList<string> Alerts, string? ListName);
