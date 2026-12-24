using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Progress;

namespace SipatOnline.Domain.UnitTests.Learning;

public sealed class LearningProgressTests
{
    private static readonly TenantId TenantId =
        new(Guid.Parse("11111111-1111-1111-1111-111111111111"));

    private static readonly DateTimeOffset KeptAt = new(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void SavingEndPosition_DoesNotCountAsWatchedOrComplete()
    {
        var progress = CreateProgress();

        var result = progress.SavePlaybackPosition(1000, DateTimeOffset.UtcNow.AddSeconds(1));

        Assert.True(result.IsSuccess);
        Assert.Equal(0, progress.WatchedPercentage);
        Assert.False(progress.IsCompleted);
        Assert.Equal(1000, progress.LastPlaybackPositionMilliseconds);
    }

    [Fact]
    public void VerifiedRanges_AreUnionedAndCompleteAtThreshold()
    {
        var progress = CreateProgress();
        var now = DateTimeOffset.UtcNow.AddSeconds(1);

        Assert.True(progress.RecordVerifiedRange(0, 500, now).IsSuccess);
        Assert.True(progress.RecordVerifiedRange(400, 900, now.AddSeconds(1)).IsSuccess);
        Assert.True(progress.RecordVerifiedRange(0, 500, now.AddSeconds(2)).IsSuccess);

        Assert.Equal(900, progress.WatchedMilliseconds);
        Assert.Equal(90, progress.WatchedPercentage);
        Assert.True(progress.IsCompleted);
        Assert.Equal(now.AddSeconds(1), progress.CompletedAt);
    }

    [Fact]
    public void VerifiedRanges_MergeAdjacentIntervals()
    {
        var progress = CreateProgress();
        var now = DateTimeOffset.UtcNow.AddSeconds(1);

        Assert.True(progress.RecordVerifiedRange(0, 400, now).IsSuccess);
        Assert.True(progress.RecordVerifiedRange(400, 900, now.AddSeconds(1)).IsSuccess);

        Assert.Equal(new WatchedRange(0, 900), Assert.Single(progress.WatchedRanges));
    }

    [Fact]
    public void VerifiedRangeOutsideDuration_IsRejectedWithoutChangingProgress()
    {
        var progress = CreateProgress();

        var result = progress.RecordVerifiedRange(0, 1001, DateTimeOffset.UtcNow.AddSeconds(1));

        Assert.False(result.IsSuccess);
        Assert.Equal("learning.progress.range_invalid", result.Error.Code);
        Assert.Empty(progress.WatchedRanges);
        Assert.False(progress.IsCompleted);
    }

    [Fact]
    public void CompletedProgress_RemainsCompletedWhenPositionChanges()
    {
        var progress = CreateProgress();
        var now = DateTimeOffset.UtcNow.AddSeconds(1);
        Assert.True(progress.RecordVerifiedRange(0, 900, now).IsSuccess);

        var result = progress.SavePlaybackPosition(100, now.AddSeconds(1));

        Assert.True(result.IsSuccess);
        Assert.True(progress.IsCompleted);
        Assert.Equal(now, progress.CompletedAt);
        Assert.Equal(100, progress.LastPlaybackPositionMilliseconds);
    }

    [Fact]
    public void APositionThatArrivesLate_DoesNotReplaceTheNewerOne()
    {
        var progress = CreateProgress();
        var now = DateTimeOffset.UtcNow.AddMinutes(1);
        Assert.True(progress.SavePlaybackPosition(800, now).IsSuccess);

        var late = progress.SavePlaybackPosition(300, now.AddSeconds(-5));

        Assert.True(late.IsSuccess);
        Assert.Equal((800, now), (progress.LastPlaybackPositionMilliseconds, progress.LastAccessedAt));
    }

    [Theory]
    [InlineData(900, true, null)]
    [InlineData(899, false, null)]
    [InlineData(899, true, "learning.progress.completion_invalid")]
    [InlineData(900, false, "learning.progress.completion_invalid")]
    public void KeptProgress_IsCompletedOnlyWhenEnoughWasWatched(long watched, bool completed, string? refusal)
    {
        var result = Reopen(new KeptProgress(500, KeptAt, KeptAt, completed ? KeptAt : null, [new WatchedRange(0, watched)]));

        Assert.Equal(refusal, result.IsSuccess ? null : result.Error.Code);
    }

    [Fact]
    public void KeptProgress_ThatCannotBeOfTheVideo_IsRefused()
    {
        KeptProgress[] impossible =
        [
            new(1001, KeptAt, KeptAt, null, []),
            new(0, KeptAt, KeptAt, null, [new WatchedRange(500, 1001)]),
            new(0, KeptAt, KeptAt, null, [new WatchedRange(0, 300), new WatchedRange(200, 400)]),
            new(0, KeptAt, KeptAt.AddSeconds(-1), null, []),
            new(0, KeptAt, KeptAt, KeptAt.AddSeconds(-1), [new WatchedRange(0, 900)]),
        ];

        Assert.All(impossible, kept => Assert.Equal(LearningProgressErrors.PersistedDataInvalid, Reopen(kept).Error));
    }

    private static Result<LearningProgress> Reopen(KeptProgress kept) => LearningProgress.Reconstitute(Guid.NewGuid(), Lesson(), kept);

    private static WatchedLesson Lesson() => new(TenantId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1000, 90);

    private static LearningProgress CreateProgress()
    {
        var result = LearningProgress.Start(Lesson(), DateTimeOffset.UtcNow);
        Assert.True(result.IsSuccess);
        return result.Value;
    }
}
