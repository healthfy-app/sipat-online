using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.CompanyVideos;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.CompanyVideos;

/// <summary>Who may send a video as a company, and what each one is told.</summary>
public sealed class CompanyVideoSendingTests
{
    [Fact]
    public async Task Whoever_enters_may_send_videos_as_their_company_and_nothing_else()
    {
        var scene = new CompanyVideoScene();

        var entered = await scene.Sending.EnterAsync(2_000, default);

        Assert.Equal(scene.Company, entered.Value.Value);
        Assert.True(scene.Library.Grant.Covers(CatalogPermission.SendVideos, scene.Company));
        Assert.False(scene.Library.Grant.Covers(CatalogPermission.SendVideos, Guid.NewGuid()));
        Assert.False(scene.Library.Grant.Covers(CatalogPermission.DeleteVideo, scene.Company));
    }

    [Fact]
    public async Task Without_a_company_there_is_nobody_to_send_as()
    {
        Assert.Equal(LearningErrors.CompanyRequired, (await new CompanyVideoScene(null).Sending.EnterAsync(null, default)).Error);
    }

    [Fact]
    public async Task The_plan_comes_before_the_terms_and_the_refusal_names_what_is_missing()
    {
        var scene = new CompanyVideoScene(Guid.NewGuid(), new FakeCompanyVideoAccounts(termsAccepted: false)) { Plan = CompanyPlan.Ouro };

        var refused = await scene.Sending.EnterAsync(null, default);

        Assert.Equal(PlanFeature.Videos, Assert.IsType<PlanRefusal>(refused.Error).Feature);
    }

    [Fact]
    public async Task Without_the_terms_each_one_is_told_who_accepts_them()
    {
        var terms = new FakeCompanyVideoAccounts(termsAccepted: false);
        var administrator = new CompanyVideoScene(Guid.NewGuid(), terms);
        var coordinator = new CompanyVideoScene(Guid.NewGuid(), terms) { Reach = CompanyReach.Coordinator([Guid.NewGuid()]) };

        Assert.Equal(CompanyVideoErrors.TermsRequired, (await administrator.Sending.EnterAsync(null, default)).Error);
        Assert.Equal(CompanyVideoErrors.TermsRequiredOfAdministrator, (await coordinator.Sending.EnterAsync(null, default)).Error);
    }

    [Theory]
    [InlineData(100L, true)]
    [InlineData(101L, false)]
    public async Task Only_what_fits_in_the_room_of_the_company_enters(long size, bool enters)
    {
        var scene = new CompanyVideoScene(Guid.NewGuid(), new FakeCompanyVideoAccounts { Room = new CompanyVideoRoom(900, 1_000) });

        var entered = await scene.Sending.EnterAsync(size, default);

        Assert.Equal(enters, entered.IsSuccess);
        Assert.Equal(enters, scene.Library.Grant.Covers(CatalogPermission.SendVideos, scene.Company));
        if (!enters) Assert.Equal(CompanyVideoErrors.QuotaExceeded(900, 1_000), entered.Error);
    }

    [Fact]
    public async Task The_terms_come_before_the_room()
    {
        var scene = new CompanyVideoScene(Guid.NewGuid(), new FakeCompanyVideoAccounts(termsAccepted: false) { Room = new CompanyVideoRoom(1_000, 1_000) });

        Assert.Equal(CompanyVideoErrors.TermsRequired, (await scene.Sending.EnterAsync(1, default)).Error);
        Assert.False(scene.Library.Grant.Covers(CatalogPermission.SendVideos, scene.Company));
    }

    [Fact]
    public async Task An_upload_goes_on_only_for_the_company_that_opened_it()
    {
        var scene = new CompanyVideoScene();
        var (own, others) = (Guid.NewGuid(), Guid.NewGuid());
        scene.Opened.Opened[own] = scene.Company!.Value;
        scene.Opened.Opened[others] = Guid.NewGuid();

        Assert.True((await scene.Sending.ContinueAsync(own, default)).IsSuccess);
        Assert.Equal(CompanyVideoErrors.UploadNotFound, (await scene.Sending.ContinueAsync(others, default)).Error);
        Assert.Equal(CompanyVideoErrors.UploadNotFound, (await scene.Sending.ContinueAsync(Guid.NewGuid(), default)).Error);
    }
}
