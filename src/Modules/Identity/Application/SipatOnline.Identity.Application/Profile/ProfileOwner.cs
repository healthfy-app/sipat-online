using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Profile;

/// <summary>The company a person, or what they keep of themselves, is of: none for the people of the operation.</summary>
public sealed record ProfileOwner(TenantId? TenantId);
