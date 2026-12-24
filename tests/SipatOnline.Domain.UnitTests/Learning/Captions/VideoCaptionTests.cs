using SipatOnline.Learning.Domain.Captions;

namespace SipatOnline.Domain.UnitTests.Learning.Captions;

public sealed class VideoCaptionTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_failed_try_keeps_the_subtitles_it_had_and_spends_an_attempt()
    {
        var caption = new VideoCaption(Guid.NewGuid(), CaptionLanguages.Portuguese);
        caption.Record(CaptionOutcome.Made("WEBVTT", "whisper"), caption.UpdatedAt, Now);

        caption.Record(CaptionOutcome.Failed(new string('x', 600)), caption.UpdatedAt, Now.AddMinutes(1));

        Assert.Equal(CaptionStatus.Failed, caption.Status);
        Assert.Equal("WEBVTT", caption.Vtt);
        Assert.Equal("whisper", caption.Engine);
        Assert.Equal(1, caption.Attempts);
        Assert.Equal(500, caption.Error!.Length);
    }

    [Fact]
    public void A_translation_made_again_by_itself_leaves_a_corrected_or_turned_off_one_alone()
    {
        var corrected = new VideoCaption(Guid.NewGuid(), "es");
        corrected.ReplaceByHand("WEBVTT", Now);
        Assert.False(corrected.QueueTranslation(keepRevised: true, Now.AddMinutes(1)));
        Assert.Equal(CaptionStatus.Ready, corrected.Status);
        Assert.True(corrected.Revised);

        Assert.True(corrected.QueueTranslation(keepRevised: false, Now.AddMinutes(2)));
        Assert.Equal(CaptionStatus.Queued, corrected.Status);
        Assert.False(corrected.Revised);

        var off = new VideoCaption(Guid.NewGuid(), "es");
        off.SetDisabled(true, Now);
        Assert.False(off.QueueTranslation(keepRevised: false, Now.AddMinutes(1)));
        Assert.Equal(CaptionStatus.Disabled, off.Status);
    }

    [Fact]
    public void A_file_sent_by_hand_stays_turned_off_and_only_ready_portuguese_feeds_the_translations()
    {
        var off = new VideoCaption(Guid.NewGuid(), CaptionLanguages.Portuguese);
        off.SetDisabled(true, Now);
        off.ReplaceByHand("WEBVTT", Now);
        Assert.Equal(CaptionStatus.Disabled, off.Status);
        Assert.Equal(VideoCaption.ManualEngine, off.Engine);
        Assert.False(off.FeedsTranslations);

        var on = new VideoCaption(Guid.NewGuid(), CaptionLanguages.Portuguese);
        on.ReplaceByHand("WEBVTT", Now);
        Assert.True(on.FeedsTranslations);
        Assert.False(new VideoCaption(Guid.NewGuid(), "es").FeedsTranslations);
    }
}
