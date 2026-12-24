using SipatOnline.Learning.Application.Captions.Work;

namespace SipatOnline.Learning.Application.Dubs;

/// <summary>
/// Makes the dub the queue picked: every sentence of the subtitles spoken in the voice of who says it, fitted to its time and
/// laid over the original. What becomes of the outcome is <see cref="DubResults"/>'s.
/// </summary>
public sealed class DubMaking(IDubStudio studio, DubCasting casting, DubResults results, DubSettings settings, QueueTry tries, IDubLog log)
{
    public async Task MakeAsync(CaptionJob job, CancellationToken cancellationToken)
    {
        // null: deleted since the queue picked it
        if (await results.AskedAsync(job, cancellationToken) is not { } asked) return;

        await tries.RunAsync(
            job.VideoId,
            QueuedWork.Dubbing(job.Language),
            async () =>
            {
                var made = await SpeakAsync(job, asked.Voice, cancellationToken);
                if (await results.RecordAsync(job, asked, made, cancellationToken)) log.Dubbed(job.VideoId, job.Language, made.Characters);
            },
            async exception =>
            {
                log.NotDubbed(job.VideoId, job.Language, exception);
                var failed = DubOutcome.Failed(WorkFailedException.Told(exception, DubWorkErrors.NotDubbed));
                await results.RecordAsync(job, asked, failed, CancellationToken.None);
            },
            cancellationToken);
    }

    /// <summary>The whole dub, spoken and kept.</summary>
    private async Task<DubOutcome> SpeakAsync(CaptionJob job, string voice, CancellationToken cancellationToken)
    {
        var subtitles = await results.SubtitlesAsync(job, cancellationToken) ?? throw new WorkFailedException(DubWorkErrors.NoSubtitles);
        var rendition = DubLanguages.RenditionOf(job.Language) ?? throw new WorkFailedException(DubWorkErrors.NoVoice);
        var cues = WebVtt.Read(subtitles);
        if (cues.Count == 0) throw new WorkFailedException(DubWorkErrors.SubtitlesEmpty);

        var cast = await casting.OfAsync(job.VideoId, voice, cancellationToken);
        var lines = cast.LinesOf(cues);
        var speakers = lines.Select(line => studio.SpeakerOf(line.Role)).ToList();
        var recording = studio.Record(job.VideoId);
        var durations = new List<double>(lines.Count);
        foreach (var (line, speaker) in lines.Zip(speakers))
            durations.Add(await recording.SpeakAsync(line.Sentence.Text, job.Language, speaker, cancellationToken));

        var places = DubTiming.Plan(lines.Select(line => line.Sentence).ToList(), durations, settings.MaximumSpeed);
        await recording.KeepAsync(places, rendition, cancellationToken);
        return DubOutcome.Made(string.Join(", ", speakers.Distinct()), lines.Sum(line => line.Sentence.Text.Length));
    }
}
