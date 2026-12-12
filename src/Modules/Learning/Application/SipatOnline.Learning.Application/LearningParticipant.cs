using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application;

/// <summary>The participant who is watching, and their company.</summary>
public sealed record LearningParticipant(Guid Id, TenantId Tenant);
