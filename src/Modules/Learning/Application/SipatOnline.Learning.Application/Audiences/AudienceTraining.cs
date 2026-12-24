using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Reach;
using SipatOnline.Sipats.Contracts;

namespace SipatOnline.Learning.Application.Audiences;

/// <summary>The company the request runs in, and the training of it whoever asks reaches.</summary>
public sealed class AudienceTraining(ITenantContext tenantContext, IReachedTrainings trainings, ITrainingRecords records)
{
    public Result<Guid> Company() =>
        tenantContext.CurrentTenantId is { IsEmpty: false } tenant
            ? Result<Guid>.Success(tenant.Value)
            : LearningErrors.TenantRequired;

    /// <summary>The company, when whoever asks sees the training (and, to change it, when it is theirs and not ended).</summary>
    public async Task<Result<Guid>> FindAsync(Guid sipatId, bool changes, CancellationToken token)
    {
        var company = Company();
        if (!company.IsSuccess) return company;
        var refused = changes
            ? await trainings.RefuseChangingAsync(company.Value, sipatId, token)
            : await trainings.RefuseSeeingAsync(company.Value, sipatId, token);
        return refused is null ? company : Result<Guid>.Failure(refused);
    }

    /// <summary>
    /// Nobody else changes the training until the caller's transaction ends. Why it is no longer theirs to change, or null:
    /// it is looked at again, because whoever was changing it before may have ended or deleted it.
    /// </summary>
    public async Task<DomainError?> HoldAsync(Guid companyId, Guid sipatId, CancellationToken token)
    {
        await records.HoldAsync(sipatId, token);
        return await trainings.RefuseChangingAsync(companyId, sipatId, token);
    }
}
