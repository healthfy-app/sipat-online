namespace SipatOnline.Learning.Application.Dubs;

/// <summary>
/// Chooses who says each sentence of a dub. Listening to a video is paid for by the minute, so its people are heard once and
/// kept: another dub, or a voice corrected by hand, does not listen again.
/// </summary>
public sealed class DubCasting(IVideoCasts casts, IVideoPeople people, IDubLog log)
{
    /// <param name="voice">What was asked for, one of <see cref="DubVoices"/>.</param>
    public async Task<IDubCast> OfAsync(Guid videoId, string voice, CancellationToken cancellationToken)
    {
        if (voice != DubVoices.Each) return new OneVoice(voice);
        if (await casts.FindAsync(videoId, cancellationToken) is { } kept) return kept;

        try
        {
            var cast = VideoCast.Of(videoId, await people.ListenAsync(videoId, cancellationToken));
            await casts.KeepAsync(cast, cancellationToken);
            log.PeopleHeard(videoId, cast.People.Count);
            return cast;
        }
        catch (WorkFailedException exception)
        {
            // a dub in one voice is better than none; the panel says so, and the next one listens again
            log.PeopleNotTold(videoId, exception);
            return new OneVoice(DubVoices.Female);
        }
    }
}
