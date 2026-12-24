using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>
/// What the people limit is without the database: how far it goes and who fits in it. One person, one access; a company
/// without a limit has as many as it wants.
/// </summary>
public static class CompanyPeopleLimit
{
    public const int Maximum = 1_000_000;

    public const string ErrorCode = "tenant.people_limit.reached";

    /// <summary>No limit, or one from 1 to <see cref="Maximum"/>.</summary>
    public static bool IsValid(int? maxPeople) => maxPeople is null or (>= 1 and <= Maximum);


    /// <summary>
    /// How many more people fit under <paramref name="limit"/> with <paramref name="active"/> already in: an inactive person
    /// gave their place back, and a limit lowered under what the company has takes nobody out.
    /// </summary>
    public static int Room(int limit, int active) => Math.Max(0, limit - active);

    /// <summary>Why <paramref name="adding"/> more people do not fit, or null when they do (or nobody is being added).</summary>
    /// <param name="told">Whether who is adding may know the numbers: they are the company's, not a unit's.</param>
    public static DomainError? Refusal(int limit, int active, int adding, bool told = true) =>
        adding > 0 && adding > Room(limit, active) ? TenancyErrors.PeopleLimitReached(limit, Room(limit, active), told) : null;
}
