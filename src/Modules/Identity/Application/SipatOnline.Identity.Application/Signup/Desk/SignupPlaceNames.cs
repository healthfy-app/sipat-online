namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>The names of the units and sectors of a company, by id.</summary>
public sealed record SignupPlaceNames(IReadOnlyDictionary<Guid, string> Units, IReadOnlyDictionary<Guid, string> Sectors);
