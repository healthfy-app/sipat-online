using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>The company of the address, and the training of it whoever asks reaches.</summary>
public sealed class ProgramAccess(ITenantContext tenantContext, IProgramTrainings trainings)
{
    public Result<Guid> Company() =>
        tenantContext.CurrentTenantId is { IsEmpty: false } tenant
            ? Result<Guid>.Success(tenant.Value)
            : Result<Guid>.Failure(ProgramErrors.TenantRequired);

    /// <summary>The training, when whoever asks sees it; to change it, when it is theirs.</summary>
    public async Task<Result<ProgramTraining>> FindAsync(Guid sipatId, bool changes, CancellationToken cancellationToken)
    {
        var company = Company();
        return company.IsSuccess
            ? await trainings.FindAsync(company.Value, sipatId, changes, cancellationToken)
            : Result<ProgramTraining>.Failure(company.Error);
    }

    /// <summary>The audit tenant of the address, as the old service wrote it (none when there is no company).</summary>
    public TenantId? AuditTenant => tenantContext.CurrentTenantId ?? default;
}
