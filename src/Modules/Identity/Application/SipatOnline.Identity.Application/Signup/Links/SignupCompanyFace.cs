namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>What the desk shows of the company itself: its address key, its color and how many people it bought.</summary>
public sealed record SignupCompanyFace(string Key, string PrimaryColor, int? MaxPeople);
