using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Learning.Application.CompanyCertificates;

/// <summary>Which certificates the page shows: of the people of a place, of one training (or all), found by the search.</summary>
public sealed record CertificateFilter(PeopleScope Scope, Guid? Training = null, string? Search = null);
