using System.Globalization;
using SipatOnline.Learning.Application.Conversion;

namespace SipatOnline.Application.UnitTests.Learning.Conversion;

/// <summary>What the worker of the conversion does at each turn: the uploads and, at night, the videos online without a 480p.</summary>
public sealed class ConversionTurnTests
{
    private readonly ConversionScene scene = new();

    [Fact]
    public async Task At_night_an_upload_waits_for_one_video_of_the_library_at_most()
    {
        var (first, second, third, upload) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        foreach (var video in new[] { first, second, third }) Online(video);

        // the first is converted and the second is in the queue when the upload arrives
        for (var turn = 0; turn < 3; turn++) Assert.True(await TurnAsync());
        scene.Library.Videos[upload] = false;
        scene.Library.Waiting.Enqueue(new ClaimedConversionJob(Guid.NewGuid(), upload, Attempts: 1));
        for (var turn = 0; turn < 4; turn++) Assert.True(await TurnAsync());

        Assert.False(await TurnAsync());
        Assert.Equal([first, second, upload, third], scene.Library.Done);
    }

    [Fact]
    public async Task A_video_that_gives_trouble_is_tried_once_a_night()
    {
        var video = Guid.NewGuid();
        Online(video);
        scene.Library.WithoutFile.Add(video);

        Assert.False(await TurnAsync());
        Assert.False(await TurnAsync());
        Assert.Equal(["not queued"], scene.Log.Lines);

        scene.Clock.Now = ConversionScene.Night.AddDays(1);
        Assert.False(await TurnAsync());
        Assert.Equal(["not queued", "not queued"], scene.Log.Lines);
    }

    [Theory]
    [InlineData("2026-12-23T02:59:59Z", true)]
    [InlineData("2026-12-23T03:00:00Z", false)]
    public void Tonight_ends_at_midnight_in_Brasilia(string moment, bool stillTried)
    {
        var video = Guid.NewGuid();
        var tried = new TriedTonight(scene.Clock);
        tried.Videos.Add(video);

        scene.Clock.Now = DateTimeOffset.Parse(moment, CultureInfo.InvariantCulture);

        Assert.Equal(stillTried, tried.Videos.Contains(video));
    }

    private Task<bool> TurnAsync() => scene.Turn.RunAsync(default);

    private void Online(Guid video)
    {
        scene.Library.Videos[video] = true;
        scene.Library.WithoutSd480.Add(video);
    }
}
