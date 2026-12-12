using SipatOnline.BuildingBlocks.Application.Plans;

namespace SipatOnline.BuildingBlocks.Endpoints;

/// <summary>The plan feature a route asks for, kept with the route: the gate refuses without it, and the contract shows it.</summary>
public sealed record RequiresPlan(PlanFeature Feature);
