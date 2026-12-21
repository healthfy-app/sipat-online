using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Audiences;

/// <summary>The company the request runs in, and the training of it whoever asks reaches.</summary>
public sealed class AudienceTraining(ITenantContext tenantContext, IReachedTrainings trainings)
{
    public Result<Guid> Company() =>
        tenantContext.CurrentTenantId is { IsEmpty: false } tenant
            ? Result<Guid>.Success(tenant.Value)
            : Result<Guid>.Failure(new DomainError("tenant.context.required", "Não foi possível identificar a empresa."));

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
}
