using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain.Plans;
using SipatOnline.Learning.Application.CompanyVideos;
using SipatOnline.Learning.Application.PlanSubjects;
using SipatOnline.Learning.Domain.PlanSubjects;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>
/// The plan of the company of the request, read once per request: a use case asks the same thing several times (saving a
/// training asks for the games three times). Kept per company, so a request that changes company reads again; the class is
/// scoped and nothing here outlives the request.
/// </summary>
public sealed class ProgramPlan(ITenantContext tenant, ICompanyPlans plans, IPlanSubjectStore subjects, IPrivateVideos videos) : IProgramPlan
{
    private static readonly IReadOnlySet<Guid> None = new HashSet<Guid>();

    private Guid? company;
    private Task<CompanyCapabilities>? capabilities;
    private Task<IReadOnlySet<Guid>>? hiddenSubjects;
    private Task<IReadOnlySet<Guid>>? hiddenVideos;

    public async Task<bool> HasGamesAsync(CancellationToken cancellationToken) => (await CapabilitiesAsync(cancellationToken)).Quizzes;

    public Task<IReadOnlySet<Guid>> HiddenSubjectsAsync(CancellationToken cancellationToken) =>
        Fresh().hiddenSubjects ??= company is { } asking ? SubjectsHiddenFromAsync(asking, cancellationToken) : Task.FromResult(None);

    public Task<IReadOnlySet<Guid>> HiddenVideosAsync(CancellationToken cancellationToken) =>
        Fresh().hiddenVideos ??= company is { } asking ? VideosHiddenFromAsync(asking, cancellationToken) : Task.FromResult(None);

    public async Task<bool> HidesVideoAsync(Guid videoId, CancellationToken cancellationToken) =>
        Fresh().hiddenVideos is { } read
            ? (await read).Contains(videoId)
            : company is { } asking && await videos.IsHiddenFromAsync(asking, !(await CapabilitiesAsync(cancellationToken)).InternalVideos, videoId, cancellationToken);

    private Task<CompanyCapabilities> CapabilitiesAsync(CancellationToken cancellationToken) =>
        Fresh().capabilities ??= plans.CapabilitiesAsync(cancellationToken);

    private async Task<IReadOnlySet<Guid>> SubjectsHiddenFromAsync(Guid asking, CancellationToken cancellationToken)
    {
        var excluded = await subjects.ExcludedAsync(await plans.CurrentAsync(cancellationToken), cancellationToken);
        var owners = await subjects.OwnersAsync(cancellationToken);
        return HiddenSubjects.Of(asking, (await CapabilitiesAsync(cancellationToken)).InternalVideos, excluded, owners);
    }

    /// <summary>A video a company sent is its own: nobody else's, and the company's only while its plan has internal videos.</summary>
    private async Task<IReadOnlySet<Guid>> VideosHiddenFromAsync(Guid asking, CancellationToken cancellationToken) =>
        await videos.HiddenFromAsync(asking, withItsOwn: !(await CapabilitiesAsync(cancellationToken)).InternalVideos, cancellationToken);

    private ProgramPlan Fresh()
    {
        var current = tenant.CurrentTenantId?.Value;
        if (current == company) return this;
        (company, capabilities, hiddenSubjects, hiddenVideos) = (current, null, null, null);
        return this;
    }
}
