using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Quality;
using SipatOnline.Learning.Application.Quality.Viewers;
using SipatOnline.Learning.Domain.Quality;

namespace SipatOnline.Application.UnitTests.Quality;

/// <summary>Who is behind a number of the video quality page.</summary>
public sealed class QualityViewersTests : IQualityViewers
{
    private static readonly Guid Company = Guid.NewGuid();
    private static readonly QualityTraining Training = new(Guid.NewGuid(), "SIPAT 2026", new DateTimeOffset(2026, 12, 7, 3, 0, 0, TimeSpan.Zero), HasSessions: true);
    private static readonly SessionCut OnPhones = new(SessionTrait.Device, "phone", PlaybackTrouble.Stalled);
    private readonly List<(QualityFilter Filter, SessionCut Cut)> asked = [];

    [Fact]
    public async Task They_are_of_the_training_the_page_opens_on_and_of_the_group_that_was_chosen()
    {
        var viewers = await AskAsync(null, FakeCurrentActor.Operator, Training);

        Assert.Equal("Ana Lima", Assert.Single(viewers.Value.Items).Person);
        Assert.Equal((new QualityFilter(Company, Training.Id, 2), OnPhones), Assert.Single(asked));
    }

    [Fact]
    public async Task A_company_without_trainings_has_nobody()
    {
        Assert.Equal(0, (await AskAsync(null, FakeCurrentActor.Operator)).Value.TotalCount);
        Assert.Empty(asked);
    }

    [Fact]
    public async Task Only_the_operation_asks_and_only_of_a_training_of_the_company()
    {
        Assert.Equal(PlaybackQualityErrors.Forbidden, (await AskAsync(null, FakeCurrentActor.Administrator, Training)).Error);
        Assert.Equal(PlaybackQualityErrors.TrainingNotFound, (await AskAsync(Guid.NewGuid(), FakeCurrentActor.Operator, Training)).Error);
        Assert.Empty(asked);
    }

    private Task<Result<Page<QualityViewer>>> AskAsync(Guid? training, ICurrentActor actor, params QualityTraining[] trainings)
    {
        var store = new FakeQualityCompany(new QualityCompany(Company, "Empresa Cedro", "cedro", trainings));
        var reading = new CompanyQualityReading(new FakeTenantContext(null), actor, store, new WorstPlayback(new NobodyHadTrouble()));
        return new ListQualityViewers(reading, this).HandleAsync(new(Company, training, 2, OnPhones, ListAsked.Of(null, null, null, null, null)), default);
    }

    Task<Page<QualityViewer>> IQualityViewers.InAsync(QualityFilter filter, SessionCut cut, ListAsked list, CancellationToken cancellationToken)
    {
        asked.Add((filter, cut));
        return Task.FromResult(list.Page.Of([new QualityViewer(Guid.NewGuid(), "Ana Lima", "ana", null, 3, 2, 0, 4)], 1));
    }
}
