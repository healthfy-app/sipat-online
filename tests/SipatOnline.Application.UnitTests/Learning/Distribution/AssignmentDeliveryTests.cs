using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Learning.Application.Distribution;
using SipatOnline.Learning.Domain.Audiences;
using SipatOnline.Learning.Domain.Distribution;

namespace SipatOnline.Application.UnitTests.Learning.Distribution;

/// <summary>Who holds the days of a company's live trainings as people arrive, move and trainings change who they are for.</summary>
public sealed class AssignmentDeliveryTests
{
    private static readonly Guid Company = Guid.NewGuid();
    private static readonly Guid SaoPaulo = Guid.NewGuid();
    private static readonly Guid Minas = Guid.NewGuid();
    private static readonly Guid Ana = Guid.NewGuid();
    private static readonly Guid Bruno = Guid.NewGuid();
    private readonly List<string> journal = [];
    private readonly FakeDistributionPeople company = new();
    private readonly FakeAssignedDays days;
    private readonly LiveTrack monday = new(Guid.NewGuid(), Guid.NewGuid(), "SIPAT de São Paulo");
    private readonly LiveTrack tuesday;

    public AssignmentDeliveryTests()
    {
        days = new FakeAssignedDays(journal);
        tuesday = monday with { TrackId = Guid.NewGuid() };
        company.Live.AddRange([monday, tuesday, new LiveTrack(Guid.NewGuid(), Guid.NewGuid(), "SIPAT de todos")]);
        company.Audiences[monday.SipatId] = new TrainingAudience([new AudienceTarget(SaoPaulo, null)]);
        days.Places.AddRange([new PlacedParticipant(Ana, Minas, null), new PlacedParticipant(Bruno, SaoPaulo, null)]);
    }

    private AssignmentDelivery Delivery => new(company, days, days, new FakeUnitOfWork(journal));

    [Fact]
    public async Task Who_arrives_is_given_what_is_live_and_an_import_looks_only_at_who_came_in_it()
    {
        days.Missing.AddRange([monday, tuesday]);

        Assert.Equal(2, await Delivery.EnsureAssignmentsAsync(Company, [Ana], default));
        Assert.Equal(2, await Delivery.EnsureAssignmentsAsync(Company, [Ana, Bruno], default));
        Assert.Equal(2, await Delivery.CatchUpAsync(Company, default));
        Assert.Equal(0, await Delivery.EnsureAssignmentsAsync(Company, [], default));

        Assert.Equal(3, days.Asked.Count);
        Assert.Equal([Ana], days.Asked[0].People!);
        Assert.Equal([Ana, Bruno], days.Asked[1].People!);
        Assert.Null(days.Asked[2].People);
        Assert.All(days.Asked, asked => Assert.Null(asked.SipatId));
    }

    [Fact]
    public async Task Who_moves_is_given_what_is_for_the_new_place_and_loses_every_day_of_what_was_only_for_the_old_one()
    {
        days.Missing.AddRange([monday, tuesday]);

        var sync = await Delivery.PlacementChangedAsync(Company, [new PlacementBefore(Ana, SaoPaulo, null), new PlacementBefore(Bruno, SaoPaulo, null)], default);

        Assert.Equal([(monday.TrackId, Ana), (tuesday.TrackId, Ana)], days.Removed);
        Assert.Equal((2, 2), (sync.Added, sync.Removed));
        Assert.Equal(["SIPAT de São Paulo"], sync.ReceivedTrainings);
        Assert.Equal([Ana, Bruno], Assert.Single(days.Asked).People!);
        // nobody starts the days between the look at who did and the days going away
        Assert.Equal(["begin", "hold:2", "started", "remove", "commit"], journal);
    }

    [Fact]
    public async Task Who_already_started_the_training_keeps_all_of_it()
    {
        days.Started.Add(Ana);

        var sync = await Delivery.PlacementChangedAsync(Company, [new PlacementBefore(Ana, SaoPaulo, null)], default);

        Assert.Empty(days.Removed);
        Assert.Equal(0, sync.Removed);
    }

    [Fact]
    public async Task A_training_that_changed_who_it_is_for_reaches_the_new_ones_and_leaves_the_others()
    {
        days.Missing.Add(monday);

        var sync = await Delivery.AudienceChangedAsync(Company, monday.SipatId, TrainingAudience.Everyone, default);

        Assert.Equal([(monday.TrackId, Ana), (tuesday.TrackId, Ana)], days.Removed);
        Assert.Equal((1, 2), (sync.Added, sync.Removed));
        Assert.Equal((null, monday.SipatId), Assert.Single(days.Asked));
    }

    [Fact]
    public async Task With_nobody_moved_or_nothing_live_there_is_nothing_to_do()
    {
        Assert.Equal(AssignmentSync.Nothing, await Delivery.PlacementChangedAsync(Company, [], default));
        company.Live.Clear();
        Assert.Equal(AssignmentSync.Nothing, await Delivery.PlacementChangedAsync(Company, [new PlacementBefore(Ana, SaoPaulo, null)], default));
        Assert.Equal(AssignmentSync.Nothing, await Delivery.AudienceChangedAsync(Company, monday.SipatId, TrainingAudience.Everyone, default));
        Assert.Empty(days.Asked);
    }
}
