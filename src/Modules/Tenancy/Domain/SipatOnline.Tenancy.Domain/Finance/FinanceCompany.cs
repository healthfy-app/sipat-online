using SipatOnline.BuildingBlocks.Domain.Plans;

namespace SipatOnline.Tenancy.Domain.Finance;

/// <summary>A company as the finance screen needs it: who it is, the plan its site price follows and whether it is on.</summary>
public sealed record FinanceCompany(Guid Id, string Name, CompanyPlan Plan, bool IsActive, bool IsDemo = false);
