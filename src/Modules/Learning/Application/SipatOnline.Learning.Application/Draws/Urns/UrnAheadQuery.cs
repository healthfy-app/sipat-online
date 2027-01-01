using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Learning.Application.Draws.Urns;

/// <summary>Who a draw with these rules would have in its urn, among the people of these units; none is the whole company.</summary>
public sealed record UrnAheadQuery(Guid SipatEventId, DrawRule Rule, DrawChances Chances, Guid? DayId, IReadOnlyCollection<Guid> UnitIds, ListAsked List);
