using SipatOnline.Learning.Application.Playback;

namespace SipatOnline.Application.UnitTests.Learning.Playback;

public sealed class PlaybackOptionsTests
{
    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("Catalog", true)]
    [InlineData("development", true)]
    [InlineData("S3", false)]
    public void Only_the_two_places_the_videos_come_from_are_known(string? provider, bool known) =>
        Assert.Equal(known, new PlaybackOptions { Provider = provider }.IsKnown);

    [Theory]
    [InlineData(120, 10, true)]
    [InlineData(120, 0, true)]
    [InlineData(0, 10, false)]
    [InlineData(120, -1, false)]
    // the storage signs no link for more than a week
    [InlineData(7 * 24 * 60, 1, false)]
    public void A_session_lasts_something_and_its_link_what_the_storage_signs(int sessionMinutes, int marginMinutes, bool valid) =>
        Assert.Equal(valid, new PlaybackOptions
        {
            SessionLifetime = TimeSpan.FromMinutes(sessionMinutes),
            StorageLinkMargin = TimeSpan.FromMinutes(marginMinutes),
        }.HasTimes);

    [Fact]
    public void An_old_session_is_never_deleted_before_it_is_old() =>
        Assert.False(new PlaybackOptions { OldSessionsKeptFor = TimeSpan.FromHours(-1) }.HasTimes);
}
