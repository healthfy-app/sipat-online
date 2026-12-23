using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Contracts;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>The company of the address, and the training of it whoever asks reaches.</summary>
public sealed class ProgramAccess(ITenantContext tenantContext, IProgramTrainings trainings, ITrainingWindow window)
{
    public Result<Guid> Company() =>
        tenantContext.CurrentTenantId is { IsEmpty: false } tenant
            ? Result<Guid>.Success(tenant.Value)
            : Result<Guid>.Failure(LearningErrors.TenantRequired);

    /// <summary>The training, when whoever asks sees it; to change it, when it is theirs and has not ended.</summary>
    public async Task<Result<ProgramTraining>> FindAsync(Guid sipatId, bool changes, CancellationToken cancellationToken)
    {
        var company = Company();
        if (!company.IsSuccess) return Result<ProgramTraining>.Failure(company.Error);

        var found = await trainings.FindAsync(company.Value, sipatId, changes, cancellationToken);
        if (!changes || !found.IsSuccess) return found;

        // one that ended stays as it was
        return await window.RefuseFrozenAsync(found.Value.EndsAt, cancellationToken) is { } ended
            ? Result<ProgramTraining>.Failure(ended)
            : found;
    }

    /// <summary>A training created in this same request, to undo it: theirs, ended or not (see <see cref="DeleteProgramCommand"/>).</summary>
    public async Task<Result<ProgramTraining>> FindJustCreatedAsync(Guid sipatId, CancellationToken cancellationToken)
    {
        var company = Company();
        return company.IsSuccess
            ? await trainings.FindAsync(company.Value, sipatId, changes: true, cancellationToken)
            : Result<ProgramTraining>.Failure(company.Error);
    }

    /// <summary>Why the training may not end at <paramref name="endsAt"/> (after the company's last day), or null.</summary>
    public Task<DomainError?> RefuseEndAsync(DateTimeOffset endsAt, CancellationToken cancellationToken) =>
        window.RefuseEndAsync(endsAt, cancellationToken);

    /// <summary>The audit tenant of the address, as the old service wrote it (none when there is no company).</summary>
    public TenantId? AuditTenant => tenantContext.CurrentTenantId ?? default;
}
