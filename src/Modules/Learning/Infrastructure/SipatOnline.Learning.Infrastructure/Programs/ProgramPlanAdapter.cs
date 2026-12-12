using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Learning.Application.Programs;

namespace SipatOnline.Learning.Infrastructure.Programs;

public sealed class ProgramPlanAdapter(TenantPlanService plans) : IProgramPlan
{
    public async Task<bool> HasGamesAsync(CancellationToken cancellationToken) => (await plans.CapabilitiesAsync(cancellationToken)).Quizzes;

    public Task<IReadOnlySet<Guid>> HiddenSubjectsAsync(CancellationToken cancellationToken) => plans.HiddenSubjectsAsync(cancellationToken);

    public Task<IReadOnlySet<Guid>> HiddenVideosAsync(CancellationToken cancellationToken) => plans.HiddenVideosAsync(cancellationToken);
}
