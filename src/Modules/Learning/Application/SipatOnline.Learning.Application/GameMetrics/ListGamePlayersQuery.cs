using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.GameMetrics;

/// <summary>Who finished a game, of these units and of this sector (none: of any).</summary>
public sealed record ListGamePlayersQuery(Guid GameId, PeopleScope Scope, Guid? SectorId, ListAsked List);
