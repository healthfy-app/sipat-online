namespace SipatOnline.Infrastructure.Persistence;

/// <summary>The companies of a page of many, held in an object so the query that reads them is parameterized (as ids and as optional ids).</summary>
internal sealed record ChosenCompanies(Guid[] Ids, Guid?[] Optional);
