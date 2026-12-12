namespace SipatOnline.Identity.Application.Signup;

/// <summary>A unit the form offers, with the sectors to choose from in it.</summary>
public sealed record SignupUnit(Guid Id, string Name, IReadOnlyList<SignupPlace> Sectors);
