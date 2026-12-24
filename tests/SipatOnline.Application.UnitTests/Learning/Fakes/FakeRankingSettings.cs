using SipatOnline.Learning.Application.Ranking;
using SipatOnline.Learning.Domain.Ranking;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The settings of the ranking of the one company there is: open to everyone, unless said otherwise. What is saved goes to the journal.</summary>
internal sealed class FakeRankingSettings(List<string>? journal = null) : IRankingSettingsStore
{
    public RankingSettings Kept { get; set; } = new(Visible: true, ShowGroups: true, FirstNameOnly: false, Prize: null);

    public bool InPlan { get; init; } = true;

    public Task<RankingStanding> GetAsync(Guid companyId, CancellationToken cancellationToken) => Task.FromResult(new RankingStanding(Kept, InPlan));

    public Task SaveAsync(Guid companyId, RankingSettings settings, CancellationToken cancellationToken)
    {
        journal?.Add("ranking:save");
        Kept = settings;
        return Task.CompletedTask;
    }
}
