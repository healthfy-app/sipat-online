using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Learning.Application.Quality;
using SipatOnline.Learning.Domain.Quality;

namespace SipatOnline.Application.UnitTests.Quality;

/// <summary>The three readings of the video quality, and who may ask for them: the operation, outside any company.</summary>
public sealed class PlaybackQualityReadingTests
{
    private static readonly Guid Company = Guid.NewGuid();
    private static readonly QualityTraining First =
        new(Guid.NewGuid(), "SIPAT 2026", new DateTimeOffset(2026, 12, 7, 3, 0, 0, TimeSpan.Zero), HasSessions: true);

    [Theory]
    [InlineData(PlatformRoles.ClientAdmin, true)]
    [InlineData(PlatformRoles.ClientAdmin, false)]
    [InlineData(PlatformRoles.PlatformOperator, true)]
    public async Task Only_the_operation_outside_a_company_reads_it(string role, bool insideACompany)
    {
        var (tenant, actor) = (new FakeTenantContext(insideACompany ? Guid.NewGuid() : null), new FakeCurrentActor(role, "someone"));
        var reading = new CompanyQualityReading(tenant, actor, new NoStore(), new WorstPlayback(new NobodyHadTrouble()));

        var company = await new GetCompanyPlaybackQuality(reading).HandleAsync(new CompanyPlaybackQualityQuery(Company, null, null), default);
        var summary = await new GetPlaybackQualitySummary(reading, new NoRenderer(), TimeProvider.System)
            .HandleAsync(new PlaybackQualitySummaryQuery(Company, null, null), default);
        var comparison = await new ComparePlaybackQuality(tenant, actor, new NoStore(), TimeProvider.System)
            .HandleAsync(new PlaybackQualityComparisonQuery(null, null), default);

        Assert.Equal(PlaybackQualityErrors.Forbidden, company.Error);
        Assert.Equal(PlaybackQualityErrors.Forbidden, summary.Error);
        Assert.Equal(PlaybackQualityErrors.Forbidden, comparison.Error);
    }

    [Fact]
    public async Task A_company_or_a_training_that_is_not_there_says_so()
    {
        var unknown = await Reading(new OneCompany(null)).OfAsync(Company, null, null, default);
        var training = await Reading(new OneCompany(Cedro())).OfAsync(Company, Guid.NewGuid(), null, default);

        Assert.Equal(PlaybackQualityErrors.CompanyNotFound, unknown.Error);
        Assert.Equal(PlaybackQualityErrors.TrainingNotFound, training.Error);
    }

    [Fact]
    public async Task Without_a_training_chosen_it_reads_the_company_s_current_one()
    {
        var store = new OneCompany(Cedro());

        var quality = await Reading(store).OfAsync(Company, null, 2, default);

        Assert.Equal(new QualityFilter(Company, First.Id, 2), store.Added);
        Assert.Equal(First.Id, quality.Value.SipatId);
    }

    [Fact]
    public async Task A_company_without_trainings_reads_as_an_empty_day()
    {
        var quality = await Reading(new OneCompany(Cedro() with { Trainings = [] })).OfAsync(Company, null, null, default);

        Assert.Null(quality.Value.SipatId);
        Assert.Equal(24, quality.Value.ByHour.Count);
    }

    private static CompanyQualityReading Reading(IPlaybackQualityDashboardStore store) =>
        new(new FakeTenantContext(null), FakeCurrentActor.Operator, store, new WorstPlayback(new NobodyHadTrouble()));

    private static QualityCompany Cedro() => new(Company, "Empresa Cedro", "cedro", [First]);

    private sealed class OneCompany(QualityCompany? company) : IPlaybackQualityDashboardStore
    {
        public QualityFilter? Added { get; private set; }

        public Task<QualityCompany?> FindCompanyAsync(Guid companyId, CancellationToken cancellationToken) => Task.FromResult(company);

        public Task<QualityTotals> TotalsAsync(QualityFilter filter, CancellationToken cancellationToken)
        {
            Added = filter;
            return Task.FromResult(QualityTotals.None);
        }

        public Task<IReadOnlyList<HourBucket>> ByHourAsync(QualityFilter filter, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<HourBucket>>([]);

        public Task<IReadOnlyList<QualityBucket>> ByAsync(QualityDimension dimension, QualityFilter filter, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<QualityBucket>>([]);

        public Task<IReadOnlyList<int>> DaysAsync(Guid companyId, Guid trainingId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<int>>([]);

        public Task<IReadOnlyList<CompanyQualityTotals>> CompareAsync(
            DateTimeOffset from, DateTimeOffset toExclusive, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class NoRenderer : IPlaybackQualityPdfRenderer
    {
        public byte[] Render(PlaybackQualityPdfContent content) => throw new InvalidOperationException();
    }

    private sealed class NobodyHadTrouble : IWorstPlaybackStore
    {
        public Task<IReadOnlyList<QualityGroup>> VideosAsync(QualityFilter filter, int minimumSessions, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<QualityGroup>>([]);

        public Task<IReadOnlyList<QualityGroup>> PeopleAsync(QualityFilter filter, double stalledShare, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<QualityGroup>>([]);

        public Task<IReadOnlyDictionary<Guid, PlayedTitle>> TitlesAsync(IReadOnlyCollection<Guid> videoIds, CancellationToken cancellationToken) =>
            throw new InvalidOperationException();

        public Task<IReadOnlyDictionary<Guid, ViewerName>> NamesAsync(IReadOnlyCollection<Guid> personIds, CancellationToken cancellationToken) =>
            throw new InvalidOperationException();
    }

    private sealed class NoStore : IPlaybackQualityDashboardStore
    {
        public Task<QualityCompany?> FindCompanyAsync(Guid companyId, CancellationToken cancellationToken) => throw new InvalidOperationException();

        public Task<QualityTotals> TotalsAsync(QualityFilter filter, CancellationToken cancellationToken) => throw new InvalidOperationException();

        public Task<IReadOnlyList<HourBucket>> ByHourAsync(QualityFilter filter, CancellationToken cancellationToken) => throw new InvalidOperationException();

        public Task<IReadOnlyList<QualityBucket>> ByAsync(QualityDimension dimension, QualityFilter filter, CancellationToken cancellationToken) =>
            throw new InvalidOperationException();

        public Task<IReadOnlyList<int>> DaysAsync(Guid companyId, Guid trainingId, CancellationToken cancellationToken) =>
            throw new InvalidOperationException();

        public Task<IReadOnlyList<CompanyQualityTotals>> CompareAsync(
            DateTimeOffset from, DateTimeOffset toExclusive, CancellationToken cancellationToken) => throw new InvalidOperationException();
    }
}
