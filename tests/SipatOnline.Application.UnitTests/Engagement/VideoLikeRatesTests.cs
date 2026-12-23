using SipatOnline.Engagement.Application.Comments.Likes;

namespace SipatOnline.Application.UnitTests.Engagement;

public sealed class VideoLikeRatesTests
{
    [Fact]
    public void A_rate_is_the_likes_over_who_saw_the_video_and_who_liked_without_watching_counts_as_seen()
    {
        var watched = new Dictionary<string, int> { ["a"] = 10, ["b"] = 2 };
        var liked = new Dictionary<string, int> { ["a"] = 3, ["b"] = 4, ["c"] = 1 };

        Assert.Equal(30, VideoLikeRates.RateOf("a", watched, liked));
        Assert.Equal(100, VideoLikeRates.RateOf("b", watched, liked));
        Assert.Equal(0, VideoLikeRates.RateOf("nobody", watched, liked));
        Assert.Equal(4, VideoLikeRates.Viewers("b", watched, liked));
        // 8 likes over 10 + 4 + 1 people
        Assert.Equal(53, VideoLikeRates.Overall(watched, liked));
        Assert.Equal(0, VideoLikeRates.Overall(new Dictionary<string, int>(), new Dictionary<string, int>()));
    }

    [Fact]
    public void Attention_goes_to_the_least_liked_of_the_videos_enough_people_watched()
    {
        var watched = new Dictionary<string, int> { ["few"] = 4, ["loved"] = 10, ["ignored"] = 20, ["also-ignored"] = 30 };
        var liked = new Dictionary<string, int> { ["few"] = 0, ["loved"] = 10 };

        var attention = VideoLikeRates.Attention(watched, liked);

        Assert.Equal(["also-ignored", "ignored", "loved"], attention.Select(item => item.Reference));
        Assert.Equal((30, 0), (attention[0].Viewers, attention[0].Rate));
    }
}
