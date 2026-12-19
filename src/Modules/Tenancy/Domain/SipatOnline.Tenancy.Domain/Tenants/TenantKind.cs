namespace SipatOnline.Tenancy.Domain.Tenants;

/// <summary>What a tenant is: a company, whose people take the trainings, or a partner, who takes care of companies.</summary>
public enum TenantKind
{
    Company = 0,

    /// <summary>A reseller: its own address, brand and managers, and no trainings or participants of its own.</summary>
    Partner = 1,
}
