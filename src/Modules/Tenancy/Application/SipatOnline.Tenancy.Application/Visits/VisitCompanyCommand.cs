using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Visits;

/// <summary>Someone asks to work inside a company that is not theirs: the manager of its partner, or the operation when there is none.</summary>
public sealed record VisitCompanyCommand(TenantId Company, TenantId? Partner);
