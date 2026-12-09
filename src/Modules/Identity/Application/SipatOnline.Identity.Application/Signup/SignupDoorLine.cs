namespace SipatOnline.Identity.Application.Signup;

/// <summary>How many wait by the door of the login page, and how many people the company bought.</summary>
public sealed record SignupDoorLine(int Waiting, int? MaxPeople);
