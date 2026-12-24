using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Learning.Fakes.Videos;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Lessons;
using SipatOnline.Sipats.Application.Window;
using SipatOnline.Sipats.Contracts;

namespace SipatOnline.Application.UnitTests.Learning.Lessons;

public sealed class LessonAccessTests
{
    private static readonly Guid Company = Guid.NewGuid();
    private static readonly Guid Participant = Guid.NewGuid();
    private static readonly Guid Lesson = Guid.NewGuid();

    [Fact]
    public async Task Refuses_without_a_company_or_participant()
    {
        var store = new FakeLessonMediaStore(null);

        var noCompany = await Access(null, Participant.ToString(), store).MediaAsync(Lesson, CancellationToken.None);
        var noParticipant = await Access(Company, null, store).MediaAsync(Lesson, CancellationToken.None);
        var badParticipant = await Access(Company, "not-a-guid", store).MediaAsync(Lesson, CancellationToken.None);

        Assert.Equal(LearningErrors.TenantRequired, noCompany.Error);
        Assert.Equal(LearningErrors.ParticipantUnknown, noParticipant.Error);
        Assert.Equal(LearningErrors.ParticipantUnknown, badParticipant.Error);
        Assert.Null(store.Asked);
    }

    [Fact]
    public async Task Refuses_a_lesson_that_is_not_assigned()
    {
        var result = await Access(Company, Participant.ToString(), new FakeLessonMediaStore(null)).MediaAsync(Lesson, CancellationToken.None);

        Assert.Equal(LessonMediaErrors.LessonNotFound, result.Error);
    }

    [Fact]
    public async Task Returns_the_media_of_an_assigned_lesson()
    {
        var media = new LessonMedia(Guid.NewGuid(), "video/mp4", true);
        var store = new FakeLessonMediaStore(media);

        var result = await Access(Company, Participant.ToString(), store).MediaAsync(Lesson, CancellationToken.None);

        Assert.Equal(media, result.Value);
        Assert.Equal((Company, Participant, Lesson), store.Asked);
    }

    [Fact]
    public async Task Hands_the_store_the_freeze_of_a_company_with_a_term()
    {
        var store = new FakeLessonMediaStore(null);
        var now = new DateTimeOffset(2027, 3, 10, 15, 0, 0, TimeSpan.Zero);
        var term = new CompanyAccess(new DateOnly(2027, 3, 20));

        await Access(Company, Participant.ToString(), store, term, now).MediaAsync(Lesson, CancellationToken.None);
        var withTerm = store.Freeze;
        await Access(Company, Participant.ToString(), store, CompanyAccess.Open, now).MediaAsync(Lesson, CancellationToken.None);

        // the Brasília midnight that began the 10th
        Assert.Equal(new TrainingFreeze(true, new DateTimeOffset(2027, 3, 10, 3, 0, 0, TimeSpan.Zero)), withTerm);
        Assert.Equal(TrainingFreeze.None, store.Freeze);
    }

    private static LessonAccess Access(
        Guid? company, string? userId, ILessonMediaStore store, CompanyAccess? access = null, DateTimeOffset? now = null)
    {
        var actor = new FakeCurrentActor(PlatformRoles.Participant, userId);
        return new(new LearningActor(new FakeTenantContext(company), actor), store,
            new TrainingWindow(new FakeCompanyAccess(access), actor, new FixedClock(now ?? DateTimeOffset.UtcNow)));
    }
}
