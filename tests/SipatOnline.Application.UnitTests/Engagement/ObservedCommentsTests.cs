using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Application.UnitTests.Engagement;

/// <summary>What a company's people say of the videos, as the operation looks at it: everything they read, and nothing of its own there.</summary>
public sealed class ObservedCommentsTests
{
    [Fact]
    public async Task The_operation_reads_what_the_participants_read_as_nobody_of_them()
    {
        var scene = new ObservedCommentsScene();
        var comment = scene.Comments.Say();

        Assert.Equal((3, false), ((await scene.LikeAsync()).Value.Count, (await scene.LikeAsync()).Value.Liked));
        var page = (await scene.CommentsAsync()).Value;
        Assert.Equal((true, 1, false), (page.Available, page.Total, page.Moderates));
        Assert.Single((await scene.RepliesAsync(comment)).Value);

        // nothing there can be theirs: not a like, not a comment, not a video to moderate
        Assert.All(scene.Shown, viewer => Assert.Equal((Guid.Empty, null, false), (viewer.User, viewer.Picture, viewer.Moderates)));
        Assert.Equal(4, scene.Shown.Count);
    }

    [Fact]
    public async Task Only_a_video_the_participants_have_open_is_found()
    {
        Assert.Equal(CommentErrors.NoVideo, (await new ObservedCommentsScene().LikeAsync(Guid.NewGuid())).Error);

        var draft = new ObservedCommentsScene(published: false);
        Assert.Equal(CommentErrors.NoVideo, (await draft.LikeAsync()).Error);
        Assert.Equal(CommentErrors.NoVideo, (await draft.CommentsAsync()).Error);
        Assert.Empty(draft.Shown);
    }

    [Fact]
    public async Task What_left_sight_is_not_here_either()
    {
        var scene = new ObservedCommentsScene();
        var removed = scene.Comments.Say(removed: true);
        var answer = scene.Comments.Say(parent: removed);

        Assert.Equal(CommentErrors.NoComment, (await scene.RepliesAsync(removed)).Error);
        Assert.Equal(CommentErrors.NoComment, (await scene.RepliesAsync(answer)).Error);
        Assert.Equal(CommentErrors.NoComment, (await scene.RepliesAsync(99)).Error);
    }

    [Fact]
    public async Task Where_the_company_switched_them_off_there_are_none()
    {
        var scene = new ObservedCommentsScene(switchedOn: false);

        var page = (await scene.CommentsAsync()).Value;

        Assert.Equal((false, 0), (page.Available, page.Items.Count));
        Assert.Equal(CommentErrors.Unavailable, (await scene.RepliesAsync(scene.Comments.Say())).Error);
        Assert.Empty(scene.Shown);
    }

    [Theory]
    [InlineData(PlatformRoles.ClientAdmin)]
    [InlineData(PlatformRoles.Participant)]
    public async Task Only_the_operation_looks(string role)
    {
        var scene = new ObservedCommentsScene(role);

        Assert.Equal(CommentErrors.OperationOnly, (await scene.LikeAsync()).Error);
        Assert.Equal(CommentErrors.OperationOnly, (await scene.CommentsAsync()).Error);
        Assert.Equal(CommentErrors.OperationOnly, (await scene.RepliesAsync(scene.Comments.Say())).Error);
        Assert.Empty(scene.Shown);
    }
}
