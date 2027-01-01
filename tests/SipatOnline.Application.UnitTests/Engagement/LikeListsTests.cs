using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Comments.Likes.Lists;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Application.UnitTests.Engagement;

/// <summary>Who is behind the numbers of the likes is told, by name, only to who already reads the numbers, and of the same companies and days.</summary>
public sealed class LikeListsTests
{
    private static readonly ListAsked List = ListAsked.Of(null, null, null, null, null);
    private static readonly Guid Mine = Guid.NewGuid();
    private static readonly Guid Another = Guid.NewGuid();

    [Fact]
    public async Task The_administration_reads_the_names_of_its_own_company()
    {
        var scene = new LikeListsScene(CompanyReach.Administrator);

        Assert.All(await scene.EachAsync(LikesOf.ThisCompany), Assert.Null);
        Assert.Equal(5, scene.Read.Count);
        Assert.All(scene.Read, read => Assert.Equal([LikeListsScene.Company], read.Scope.Companies));
    }

    [Fact]
    public async Task A_coordinator_reads_none_of_the_names()
    {
        var scene = new LikeListsScene(CompanyReach.Coordinator([Guid.NewGuid()]));

        Assert.All(await scene.EachAsync(LikesOf.ThisCompany), refusal => Assert.Equal(CommentErrors.AdministratorReadsLikes, refusal));
        Assert.Empty(scene.Read);
    }

    [Fact]
    public async Task Of_many_companies_only_the_ones_of_who_asks_are_read()
    {
        var scene = new LikeListsScene(CompanyReach.Collaborator, CompanyScope.Of([Mine]));

        Assert.All(await scene.EachAsync(LikesOf.Companies(Mine)), Assert.Null);
        Assert.All(scene.Read, read => Assert.Equal([Mine], read.Scope.Companies));
        scene.Read.Clear();
        // the company of someone else leaves nothing to read, even asked for by its id
        Assert.All(await scene.EachAsync(LikesOf.Companies(Another)), Assert.Null);
        Assert.All(scene.Read, read => Assert.Empty(read.Scope.Companies!));
    }

    [Fact]
    public async Task A_page_of_many_companies_does_not_exist_for_who_reads_none()
    {
        var scene = new LikeListsScene(CompanyReach.Administrator);

        Assert.All(await scene.EachAsync(LikesOf.Companies(LikeListsScene.Company)), refusal => Assert.Equal(CommentErrors.NoCompanies, refusal));
        Assert.Empty(scene.Read);
    }

    [Fact]
    public async Task The_likes_are_of_the_days_the_number_was_of()
    {
        var scene = new LikeListsScene(CompanyReach.Administrator);

        await scene.LikesAsync(new(LikesOf.ThisCompany, List, Days: 7, Video: "catalog:luvas", OnlyWithWords: true));
        await scene.LikesAsync(new(LikesOf.ThisCompany, List, Day: new DateOnly(2026, 12, 8)));

        // seven days of Brasília, today one of them
        Assert.Equal(new DateTimeOffset(2026, 12, 25, 3, 0, 0, TimeSpan.Zero), scene.Read[0].Which!.Period.Since);
        Assert.Equal((null, "catalog:luvas", true), (scene.Read[0].Which!.Day, scene.Read[0].Which!.Video, scene.Read[0].Which!.OnlyWithWords));
        Assert.Equal(new DateOnly(2026, 12, 8), scene.Read[1].Which!.Day);
    }

    [Fact]
    public async Task Each_video_is_asked_its_name_once_and_one_that_is_gone_says_so()
    {
        var scene = new LikeListsScene(CompanyReach.Administrator);

        var likes = (await scene.LikesAsync(new(LikesOf.ThisCompany, List))).Value;

        Assert.Equal(["Vídeo catalog:luvas", "Vídeo catalog:luvas", "Vídeo removido"], likes.Items.Select(like => like.Title));
        Assert.Equal(["catalog:luvas", LikeListsScene.Gone], scene.Named);
        Assert.Equal("Vídeo removido", Assert.Single((await scene.CommentsAsync(new(LikesOf.ThisCompany, List))).Value.Items).Title);
    }
}
