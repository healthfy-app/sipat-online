using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Learning.Application.Draws.Urns;

/// <summary>The urn of a draw that started: whole, as it was fixed, or with who is still in it for one of its rounds.</summary>
public sealed record DrawUrnQuery(Guid DrawId, int? Round, ListAsked List);
