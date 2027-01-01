using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Registry;

/// <summary>Who is in these units and in this sector (none: in any).</summary>
public sealed record ListRegistryPeopleQuery(PeopleScope Scope, Guid? SectorId, ListAsked List);
