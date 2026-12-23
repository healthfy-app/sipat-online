using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Learning.Application.Ranking;

/// <summary>A page of the company's ranking. A company can have thousands of people, so they come a page at a time and can be searched by name.</summary>
public sealed record GetCompanyRankingQuery(PeopleScope Scope, Guid? SectorId = null, string? Period = null, string? Search = null, int? Skip = null, int? Take = null);
