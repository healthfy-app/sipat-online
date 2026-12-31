using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Learning.Application.GameMetrics;

public sealed record ListLibraryGamePlayersQuery(Guid GameId, ListAsked List);
