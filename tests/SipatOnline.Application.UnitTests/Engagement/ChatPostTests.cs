using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Application.UnitTests.Engagement;

public sealed class ChatPostTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 24, 12, 0, 0, TimeSpan.Zero);

    private static ChatPost Reported(string? keptFor = null)
    {
        var moderation = ChatPostModeration.None with { PreservedAt = keptFor is null ? null : Now, PreservedReason = keptFor };
        var post = new ChatPost(1, new ChatVoice(Guid.NewGuid(), Guid.NewGuid(), false), null, "Oi", Now, moderation);
        post.Reported(serious: true, reviewed: false, Now);
        return post;
    }

    [Fact]
    public void What_the_moderation_left_in_place_is_evidence_of_nothing()
    {
        var post = Reported();
        post.Dismissed(othersWait: true);
        Assert.Equal((Now, Now), (post.HiddenAt, post.PreservedAt));

        post.Dismissed(othersWait: false);
        Assert.Equal((null, null, null), (post.HiddenAt, post.PreservedAt, post.PreservedReason));
    }

    [Fact]
    public void What_was_taken_away_or_kept_for_a_case_stays_kept()
    {
        var removed = Reported();
        removed.Remove(removed.AuthorId, null, Now);
        removed.Dismissed(othersWait: false);
        Assert.Equal(Now, removed.PreservedAt);

        var ofACase = Reported("Pedido do jurídico");
        ofACase.Dismissed(othersWait: false);
        Assert.Equal((Now, "Pedido do jurídico"), (ofACase.PreservedAt, ofACase.PreservedReason));
    }
}
