using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Learning.Fakes.Videos;
using SipatOnline.Application.UnitTests.Learning.Videos;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Domain.Plans;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.CompanyVideos;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Application.Reach;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Application.Videos.Pictures;
using SipatOnline.Learning.Application.Videos.Playing;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.CompanyVideos;

/// <summary>The videos a company has: the list, the terms, the links, the room and the ones it can use.</summary>
public sealed class CompanyVideoLibraryTests
{
    private readonly Guid company = Guid.NewGuid();

    [Fact]
    public async Task The_list_says_where_each_video_is_used_and_what_may_still_be_sent()
    {
        var (used, loose) = (VideoScene.Video(owner: company), VideoScene.Video(owner: company));
        // two trainings of the same name are two trainings
        var reads = new FakeCompanyVideoReads([used, loose], [(used.Id, "SIPAT 2026"), (used.Id, "SIPAT 2026"), (used.Id, "Integração")]);
        var accounts = new FakeCompanyVideoAccounts(termsAccepted: false) { Room = new CompanyVideoRoom(2_000, 5_000) };

        var list = await new ListCompanyVideos(new FakeTenantContext(company), new FakeCompanyPlans(CompanyPlan.Ouro), reads, accounts)
            .HandleAsync(new ListCompanyVideosQuery(), default);

        Assert.Equal(["SIPAT 2026", "SIPAT 2026", "Integração"], list.Value.Videos[0].Trainings.Select(training => training.Title));
        Assert.Empty(list.Value.Videos[1].Trainings);
        Assert.Equal((2_000L, 5_000L, false, false), (list.Value.UsedBytes, list.Value.QuotaBytes, list.Value.TermsAccepted, list.Value.CanSend));
    }

    [Fact]
    public async Task The_terms_are_accepted_once_and_leave_one_line()
    {
        var scene = new VideoScene(company);
        var accept = new AcceptVideoTerms(
            scene.Tenant, new FakeCompanyVideoAccounts(termsAccepted: false), scene.Changes, scene.Lines, scene.Clock);

        Assert.True((await accept.HandleAsync(new AcceptVideoTermsCommand(), default)).IsSuccess);
        Assert.True((await accept.HandleAsync(new AcceptVideoTermsCommand(), default)).IsSuccess);

        var line = Assert.Single(scene.Audit.Records);
        Assert.Equal(("company.video_terms.accepted", company, scene.Actor.UserId), (line.Action, line.TenantId?.Value, line.ActorId));
        Assert.Equal(["begin", "audit:company.video_terms.accepted", "commit", "begin", "commit"], scene.Journal);
    }

    [Fact]
    public async Task A_link_someone_else_registered_stays_theirs()
    {
        var theirs = VideoScene.Video(owner: Guid.NewGuid());
        var register = new RecordingUseCase<RegisterExternalVideoCommand, PlatformCourseVideo>(
            "register", [], _ => Result<PlatformCourseVideo>.Success(theirs));

        var registered = await new RegisterCompanyExternalVideo(new FakeTenantContext(company), new(), register)
            .HandleAsync(new RegisterCompanyExternalVideoCommand("YouTube", "https://youtu.be/x", "Altura", null), default);

        Assert.Equal(company, Assert.Single(register.Calls).OwnerId);
        Assert.Equal(CompanyVideoErrors.LinkTaken, registered.Error);
    }

    [Theory]
    [InlineData(null, 20L)]
    [InlineData(50, 50L)]
    public async Task The_operation_gives_a_company_its_room_and_none_puts_the_standard_back(int? asked, long gigabytes)
    {
        var accounts = new FakeCompanyVideoAccounts { QuotaSet = (company, 1) };
        var scene = new VideoScene();
        var set = SetQuota(scene, accounts);

        var quota = await set.HandleAsync(new SetVideoQuotaCommand(company, asked), default);

        Assert.Equal(gigabytes * 1024 * 1024 * 1024, quota.Value);
        Assert.Equal(asked is null ? null : (company, quota.Value), accounts.QuotaSet);
        // the line is of the company, whoever asks being outside any
        var line = Assert.Single(scene.Audit.Records);
        Assert.Equal(("learning.company_videos.quota_changed", company, asked is null ? "padrão" : "50 GB"), (line.Action, line.TenantId!.Value.Value, line.Detail));

        // the room it has already: the same answer, and nothing to tell
        Assert.Equal(quota.Value, (await set.HandleAsync(new SetVideoQuotaCommand(company, asked), default)).Value);
        Assert.Single(scene.Audit.Records);
    }

    [Fact]
    public async Task A_room_out_of_the_limits_or_for_no_company_is_refused()
    {
        var scene = new VideoScene();
        var set = SetQuota(scene, new FakeCompanyVideoAccounts());

        Assert.Equal(CompanyVideoErrors.QuotaInvalid, (await set.HandleAsync(new SetVideoQuotaCommand(company, 0), default)).Error);
        Assert.Equal(CompanyVideoErrors.QuotaInvalid, (await set.HandleAsync(new SetVideoQuotaCommand(company, 2001), default)).Error);
        Assert.Equal(LearningErrors.CompanyNotFound, (await set.HandleAsync(new SetVideoQuotaCommand(Guid.NewGuid(), 10), default)).Error);
        Assert.Empty(scene.Journal);

        // a company does not give itself room
        Assert.Equal(LearningErrors.OperationOnly, (await SetQuota(new VideoScene(company), new FakeCompanyVideoAccounts())
            .HandleAsync(new SetVideoQuotaCommand(company, 10), default)).Error);
    }

    private SetVideoQuota SetQuota(VideoScene scene, FakeCompanyVideoAccounts accounts) => new(
        new CompanyLearningAccess(new FakeCompanyDirectory((company, "Empresa Cedro")), scene.Actor, scene.Tenant), accounts, scene.Changes, scene.Lines);

    [Fact]
    public async Task A_video_the_plan_leaves_out_is_as_if_it_did_not_exist()
    {
        var scene = new VideoScene(company);
        var (blocked, free) = (scene.Keep(VideoScene.Video()), scene.Keep(VideoScene.Video()));
        foreach (var video in new[] { blocked, free }) scene.Pictures.Kept[video.Id] = new VideoPicture([1], "image/png");
        var rule = new BlockedVideos(new FakeProgramPlan(blocked.Id), new FakeProgramQueries(), scene.Tenant);
        var file = new GetUsableVideoFile(rule, scene.Grant, new GetVideoFile(scene.Access, scene.Library, new VideoHandover(scene.Storage), scene.Links));
        var picture = new GetUsableVideoPicture(rule, scene.Pictures);

        Assert.True((await file.HandleAsync(new GetUsableVideoFileQuery(free.Id, null, false), default)).IsSuccess);
        Assert.True((await picture.HandleAsync(new GetUsableVideoPictureQuery(free.Id), default)).IsSuccess);
        Assert.Equal(VideoErrors.NotFound, (await file.HandleAsync(new GetUsableVideoFileQuery(blocked.Id, null, false), default)).Error);
        Assert.Equal(VideoErrors.PictureNotFound, (await picture.HandleAsync(new GetUsableVideoPictureQuery(blocked.Id), default)).Error);
    }

    [Fact]
    public async Task Without_a_company_every_change_asks_for_one()
    {
        var nobody = new FakeTenantContext(null);
        var scene = new VideoScene();

        Assert.Equal(LearningErrors.TenantRequired, (await new RenameCompanyVideo(nobody, new RenameVideo(scene.Changeable, scene.Library))
            .HandleAsync(new RenameCompanyVideoCommand(Guid.NewGuid(), "Altura"), default)).Error);
        Assert.Equal(LearningErrors.TenantRequired, (await new SetCompanyVideoPicture(nobody, new SetVideoPicture(scene.Changeable, scene.Pictures, scene.Clock))
            .HandleAsync(new SetCompanyVideoPictureCommand(Guid.NewGuid(), [1]), default)).Error);
        Assert.Equal(LearningErrors.TenantRequired, (await new RemoveCompanyVideoPicture(nobody, new RemoveVideoPicture(scene.Changeable, scene.Pictures))
            .HandleAsync(new RemoveCompanyVideoPictureCommand(Guid.NewGuid()), default)).Error);
    }

    private sealed class FakeCompanyVideoReads(PlatformCourseVideo[] own, (Guid Video, string Training)[] uses) : ICompanyVideoReads
    {
        public Task<IReadOnlyList<PlatformCourseVideo>> ListAsync(Guid companyId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<PlatformCourseVideo>>(own);

        public Task<ILookup<Guid, CompanyVideoTraining>> TrainingsWithAsync(Guid companyId, IReadOnlyCollection<Guid> videoIds, CancellationToken cancellationToken) =>
            Task.FromResult(uses.ToLookup(use => use.Video, use => new CompanyVideoTraining(Guid.NewGuid(), use.Training, VideoScene.Now, VideoScene.Now.AddDays(5))));
    }
}
