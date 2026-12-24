using SipatOnline.Application.UnitTests.Learning.Participation;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Catalog.Covers;
using SipatOnline.Learning.Application.Covers;

namespace SipatOnline.Application.UnitTests.Learning.Covers;

public sealed class CoverTests
{
    private readonly ParticipationScene scene = new();

    [Fact]
    public async Task The_day_and_its_training_each_have_their_picture()
    {
        var day = scene.Give();
        var covers = new Covers { [day.TrackId] = new("image/webp", [1]), [day.SipatEventId] = new("image/webp", [2]) };

        Assert.Equal([1], (await OfDay(covers, day.TrackId)).Value.Data);
        Assert.Equal([2], (await OfTraining(covers, day.TrackId)).Value.Data);
    }

    [Fact]
    public async Task One_that_was_not_sent_is_said()
    {
        var day = scene.Give();

        Assert.Equal(CoverErrors.NotSent, (await OfDay([], day.TrackId)).Error);
        Assert.Equal(CoverErrors.NotSent, (await OfTraining([], day.TrackId)).Error);
    }

    [Fact]
    public async Task The_pictures_of_a_day_that_is_not_theirs_are_not_either()
    {
        var other = Guid.NewGuid();
        var covers = new Covers { [other] = new("image/webp", [1]) };

        Assert.Equal(LearningErrors.AssignedTrackNotFound, (await OfDay(covers, other)).Error);
        Assert.Equal(LearningErrors.AssignedTrackNotFound, (await OfTraining(covers, other)).Error);
    }

    [Fact]
    public async Task The_pictures_of_a_training_that_ended_close_with_it_when_the_company_has_a_term()
    {
        var ending = new ParticipationScene { Term = ParticipationScene.WithTerm };
        var day = ending.Give(endsAt: ParticipationScene.Now.AddDays(-2));
        var covers = new Covers { [day.TrackId] = new("image/webp", [1]), [day.SipatEventId] = new("image/webp", [2]) };

        var whole = await ending.Tracks.FindAsync(day.TrackId, CancellationToken.None);

        Assert.False(whole.IsSuccess);
        Assert.Equal(whole.Error, (await new GetDayCover(ending.Tracks, covers).HandleAsync(new(day.TrackId), CancellationToken.None)).Error);
        Assert.Equal(whole.Error, (await new GetTrainingCover(ending.Tracks, covers).HandleAsync(new(day.TrackId), CancellationToken.None)).Error);
    }

    private Task<Result<PlatformCourseCover>> OfDay(Covers covers, Guid trackId) =>
        new GetDayCover(scene.Tracks, covers).HandleAsync(new(trackId), CancellationToken.None);

    private Task<Result<PlatformCourseCover>> OfTraining(Covers covers, Guid trackId) =>
        new GetTrainingCover(scene.Tracks, covers).HandleAsync(new(trackId), CancellationToken.None);

    /// <summary>The pictures by the day or the training they are of.</summary>
    private sealed class Covers : Dictionary<Guid, PlatformCourseCover>, ITrainingCovers
    {
        public Task<PlatformCourseCover?> OfDayAsync(TenantId tenantId, Guid trackId, CancellationToken token) => Task.FromResult(this.GetValueOrDefault(trackId));

        public Task<PlatformCourseCover?> OfTrainingAsync(TenantId tenantId, Guid sipatId, CancellationToken token) => Task.FromResult(this.GetValueOrDefault(sipatId));
    }
}
