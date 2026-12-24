namespace SipatOnline.Identity.Contracts;

/// <summary>Which people: of these companies, whose name or login has these words, and the stretch of them that is wanted.</summary>
public sealed record PeopleSearch(IReadOnlyCollection<Guid> Companies, string? Words, int Skip, int Take);
