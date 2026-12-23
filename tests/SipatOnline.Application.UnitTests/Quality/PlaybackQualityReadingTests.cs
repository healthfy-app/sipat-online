using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Learning.Application.Quality;

namespace SipatOnline.Application.UnitTests.Quality;

/// <summary>The three readings of the video quality, and who may ask for them: the operation, outside any company.</summary>
public sealed class PlaybackQualityReadingTests
{
    private static readonly Guid Company = Guid.NewGuid();
    private static readonly SipatOption First = new(Guid.NewGuid(), "SIPAT 2026", new DateTimeOffset(2026, 12, 7, 3, 0, 0, TimeSpan.Zero));

    [Theory]
    [InlineData(PlatformRoles.ClientAdmin, true)]
    [InlineData(PlatformRoles.ClientAdmin, false)]
    [InlineData(PlatformRoles.PlatformOperator, true)]
    public async Task Only_the_operation_outside_a_company_reads_it(string role, bool insideACompany)
    {
        var (tenant, actor) = (new FakeTenantContext(insideACompany ? Guid.NewGuid() : null), new FakeCurrentActor(role, "someone"));
        var reading = new CompanyQualityReading(tenant, actor, new NoStore());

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
        var training = await Reading(new OneCompany(Scope())).OfAsync(Company, Guid.NewGuid(), null, default);

        Assert.Equal(PlaybackQualityErrors.CompanyNotFound, unknown.Error);
        Assert.Equal(PlaybackQualityErrors.TrainingNotFound, training.Error);
    }

    [Fact]
    public async Task Without_a_training_chosen_it_reads_the_company_s_current_one()
    {
        var store = new OneCompany(Scope());

        var quality = await Reading(store).OfAsync(Company, null, 2, default);

        Assert.Equal((Company, First.Id, 2), store.Added);
        Assert.Equal(First.Id, quality.Value.SipatId);
    }

    [Fact]
    public async Task A_company_without_trainings_reads_as_an_empty_day()
    {
        var quality = await Reading(new OneCompany(Scope() with { Sipats = [], DefaultSipatId = null })).OfAsync(Company, null, null, default);

        Assert.Null(quality.Value.SipatId);
        Assert.Equal(24, quality.Value.ByHour.Count);
    }

    private static CompanyQualityReading Reading(IPlaybackQualityDashboardStore store) =>
        new(new FakeTenantContext(null), FakeCurrentActor.Operator, store);

    private static CompanyQualityScope Scope() => new(Company, "Empresa Cedro", "cedro", [First], First.Id);

    private sealed class OneCompany(CompanyQualityScope? scope) : IPlaybackQualityDashboardStore
    {
        public (Guid, Guid, int?)? Added { get; private set; }

        public Task<CompanyQualityScope?> FindScopeAsync(Guid companyId, CancellationToken cancellationToken) => Task.FromResult(scope);

        public Task<QualityAggregate> AggregateAsync(Guid companyId, Guid sipatId, int? day, CancellationToken cancellationToken)
        {
            Added = (companyId, sipatId, day);
            return Task.FromResult(new QualityAggregate(new QualityTotals(0, 0, 0, 0, 0, null), [], [], [], [], [], [], [], []));
        }

        public Task<IReadOnlyList<CompanyQualityTotals>> CompareAsync(
            DateTimeOffset from, DateTimeOffset toExclusive, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class NoRenderer : IPlaybackQualityPdfRenderer
    {
        public byte[] Render(PlaybackQualityPdfContent content) => throw new InvalidOperationException();
    }

    private sealed class NoStore : IPlaybackQualityDashboardStore
    {
        public Task<CompanyQualityScope?> FindScopeAsync(Guid companyId, CancellationToken cancellationToken) => throw new InvalidOperationException();

        public Task<QualityAggregate> AggregateAsync(Guid companyId, Guid sipatId, int? day, CancellationToken cancellationToken) =>
            throw new InvalidOperationException();

        public Task<IReadOnlyList<CompanyQualityTotals>> CompareAsync(
            DateTimeOffset from, DateTimeOffset toExclusive, CancellationToken cancellationToken) => throw new InvalidOperationException();
    }
}
