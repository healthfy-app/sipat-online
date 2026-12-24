using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Engagement.Application.Comments.Moderation;

namespace SipatOnline.Application.UnitTests.Engagement;

public sealed class CommentDeskViewTests
{
    private static readonly Guid Me = Guid.NewGuid();
    private static readonly Guid Other = Guid.NewGuid();
    private static readonly Guid MyUnit = Guid.NewGuid();
    private static readonly Guid OtherUnit = Guid.NewGuid();

    private static CommentViewer Viewer(CompanyReach reach) => new(Guid.NewGuid(), Me, "Eu", null, false, true, false, true, reach);

    [Fact]
    public void Who_answered_as_the_company_out_of_the_coordinator_s_units_is_the_company()
    {
        var coordinator = Viewer(CompanyReach.Coordinator([MyUnit]));

        Assert.True(CommentDeskView.Veiled(coordinator, fromCompany: true, Other, OtherUnit));
        Assert.False(CommentDeskView.Veiled(coordinator, fromCompany: true, Other, MyUnit));
        Assert.False(CommentDeskView.Veiled(coordinator, fromCompany: true, Me, OtherUnit));
        Assert.False(CommentDeskView.Veiled(coordinator, fromCompany: false, Other, OtherUnit));
        Assert.False(CommentDeskView.Veiled(Viewer(CompanyReach.Administrator), fromCompany: true, Other, OtherUnit));
    }

    [Fact]
    public void Who_removed_is_named_only_to_the_whole_company_or_to_who_removed_it()
    {
        var remover = Guid.NewGuid();
        var removers = new Dictionary<Guid, string> { [remover] = "Bia", [Me] = "Eu" };
        var coordinator = Viewer(CompanyReach.Coordinator([MyUnit]));

        Assert.Equal("Bia", CommentDeskView.RemovedBy(Viewer(CompanyReach.Administrator), Other, remover, removers));
        Assert.Equal("alguém da moderação", CommentDeskView.RemovedBy(coordinator, Other, remover, removers));
        Assert.Equal("Eu", CommentDeskView.RemovedBy(coordinator, Other, Me, removers));
        Assert.Null(CommentDeskView.RemovedBy(coordinator, Other, Other, removers));
        Assert.Null(CommentDeskView.RemovedBy(coordinator, Other, null, removers));
    }

    [Fact]
    public void A_training_out_of_reach_is_deleted_to_the_whole_company_and_another_one_to_a_coordinator()
    {
        var known = Guid.NewGuid();
        var titles = new Dictionary<Guid, string> { [known] = "SIPAT 2026" };

        Assert.Equal("SIPAT 2026", CommentDeskView.Training(Viewer(CompanyReach.Coordinator([MyUnit])), titles, known));
        Assert.Equal("Treinamento excluído", CommentDeskView.Training(Viewer(CompanyReach.Administrator), titles, Guid.NewGuid()));
        Assert.Equal("Outro treinamento", CommentDeskView.Training(Viewer(CompanyReach.Coordinator([MyUnit])), titles, Guid.NewGuid()));
    }

    [Fact]
    public void The_partner_s_manager_reads_and_neither_moderates_nor_silences()
    {
        var partner = Viewer(CompanyReach.PartnerManager);

        Assert.True(partner.Partner);
        Assert.False(CommentDeskView.MayModerate(partner, Other, fromOperation: false, MyUnit));
        Assert.False(CommentDeskView.MayMute(partner, Other, fromOperation: false, authorModerated: true));
    }

    [Fact]
    public void A_coordinator_moderates_their_own_and_the_people_of_their_units_and_never_mutes_the_operation()
    {
        var coordinator = Viewer(CompanyReach.Coordinator([MyUnit]));

        Assert.True(CommentDeskView.MayModerate(coordinator, Other, fromOperation: false, MyUnit));
        Assert.True(CommentDeskView.MayModerate(coordinator, Me, fromOperation: false, OtherUnit));
        Assert.False(CommentDeskView.MayModerate(coordinator, Other, fromOperation: false, OtherUnit));
        Assert.False(CommentDeskView.MayModerate(coordinator, Other, fromOperation: true, MyUnit));
        Assert.True(CommentDeskView.MayMute(coordinator, Other, fromOperation: false, authorModerated: true));
        Assert.False(CommentDeskView.MayMute(coordinator, Other, fromOperation: true, authorModerated: true));
        Assert.False(CommentDeskView.MayMute(coordinator, Me, fromOperation: false, authorModerated: true));
    }
}
