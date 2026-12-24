namespace SipatOnline.Identity.Contracts;

/// <summary>The stretch of people that was asked for, and how many the search finds in all.</summary>
public sealed record PeopleFound(int Total, IReadOnlyList<CompanyPerson> People);
