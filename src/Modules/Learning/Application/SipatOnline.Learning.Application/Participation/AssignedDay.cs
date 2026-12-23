using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Participation;

/// <summary>A day the participant may open: whose company it is and which training it is of.</summary>
public sealed record AssignedDay(TenantId Tenant, Guid SipatEventId);
