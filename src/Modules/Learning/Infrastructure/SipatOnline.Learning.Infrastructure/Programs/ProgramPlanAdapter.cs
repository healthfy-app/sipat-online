using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Learning.Application.Programs;

namespace SipatOnline.Learning.Infrastructure.Programs;

/// <summary>
/// The plan of the company of the request, read once per request: a use case asks the same thing several times (saving a
/// training asks for the games three times). Kept per company, so a request that changes company reads again; the adapter
/// is scoped and nothing here outlives the request.
/// </summary>
public sealed class ProgramPlanAdapter(TenantPlanService plans, ITenantContext tenant) : IProgramPlan
{
    private Guid? company;
    private Task<bool>? hasGames;
    private Task<IReadOnlySet<Guid>>? hiddenSubjects;
    private Task<IReadOnlySet<Guid>>? hiddenVideos;

    public Task<bool> HasGamesAsync(CancellationToken cancellationToken) =>
        Fresh().hasGames ??= GamesAsync(cancellationToken);

    public Task<IReadOnlySet<Guid>> HiddenSubjectsAsync(CancellationToken cancellationToken) =>
        Fresh().hiddenSubjects ??= plans.HiddenSubjectsAsync(cancellationToken);

    public Task<IReadOnlySet<Guid>> HiddenVideosAsync(CancellationToken cancellationToken) =>
        Fresh().hiddenVideos ??= plans.HiddenVideosAsync(cancellationToken);

    private async Task<bool> GamesAsync(CancellationToken cancellationToken) => (await plans.CapabilitiesAsync(cancellationToken)).Quizzes;

    private ProgramPlanAdapter Fresh()
    {
        var current = tenant.CurrentTenantId?.Value;
        if (current == company) return this;
        (company, hasGames, hiddenSubjects, hiddenVideos) = (current, null, null, null);
        return this;
    }
}
