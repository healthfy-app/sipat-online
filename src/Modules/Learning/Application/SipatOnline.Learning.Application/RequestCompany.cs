using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application;

/// <summary>The company of the address a request came to.</summary>
internal static class RequestCompany
{
    /// <summary>The company, or that there is none: at the operation's address nobody is in one.</summary>
    public static Result<TenantId> Company(this ITenantContext tenant) =>
        tenant.CurrentTenantId is { } company ? Result<TenantId>.Success(company) : LearningErrors.TenantRequired;
}
