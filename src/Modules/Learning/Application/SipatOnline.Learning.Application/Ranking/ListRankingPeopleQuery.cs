using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Ranking;

namespace SipatOnline.Learning.Application.Ranking;

/// <summary>Who a number of the company's ranking counts, in the same units, sector and period as the number.</summary>
/// <param name="Headcount">Which number (<see cref="RankingHeadcount"/>); none counts everyone, played or not.</param>
public sealed record ListRankingPeopleQuery(PeopleScope Scope, Guid? SectorId, string? Period, string? Headcount, ListAsked List);
