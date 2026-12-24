using System.Runtime.InteropServices;
using SipatOnline.Learning.Application.Dubs;

namespace SipatOnline.Learning.Infrastructure.Dubs;

/// <summary>
/// Hears who speaks in a video: its whole sound in one piece, so that a person keeps the same number from end to end, and then
/// how high the voice of each one is.
/// </summary>
public sealed class VideoPeople(VideoSound sound, FfmpegSound ffmpeg, WorkersAiSpeakerClient listener, VideoConversionOptions conversion)
    : IVideoPeople
{
    /// <summary>Half a minute of a voice is enough to measure it.</summary>
    private const int MeasuredBytes = 30 * VoicePitch.SampleRate * sizeof(short);

    public async Task<HeardPeople> ListenAsync(Guid videoId, CancellationToken cancellationToken)
    {
        using var folder = WorkFolder.Create(Path.Combine(ConversionWorkspace.DubFolder(conversion, videoId), "people"));
        var input = await sound.InputAsync(videoId, folder.Path, cancellationToken);
        var speech = await ffmpeg.ExtractWholeSpeechAsync(input, folder.Path, VoicePitch.SampleRate, cancellationToken);
        var turns = await listener.ListenAsync(speech.AudioPath, cancellationToken);
        return new HeardPeople(turns, await PitchesAsync(turns, speech.SamplesPath, cancellationToken));
    }

    private static async Task<Dictionary<int, double>> PitchesAsync(
        IReadOnlyList<SpeakingTurn> turns, string samplesPath, CancellationToken cancellationToken)
    {
        var pitches = new Dictionary<int, double>();
        await using var samples = File.OpenRead(samplesPath);
        foreach (var person in turns.GroupBy(turn => turn.Person))
        {
            var voice = await ReadAsync(samples, person.OrderByDescending(turn => turn.Seconds), cancellationToken);
            if (VoicePitch.Of(MemoryMarshal.Cast<byte, short>(voice.Span)) is { } pitch) pitches[person.Key] = pitch;
        }

        return pitches;
    }

    /// <summary>The samples of the turns, one after the other, until there is enough to measure.</summary>
    private static async Task<ReadOnlyMemory<byte>> ReadAsync(
        FileStream samples, IEnumerable<SpeakingTurn> turns, CancellationToken cancellationToken)
    {
        var voice = new byte[MeasuredBytes];
        var read = 0;
        foreach (var turn in turns.TakeWhile(_ => read < voice.Length))
        {
            var (start, end) = (PlaceOf(turn.Start), PlaceOf(turn.End));
            samples.Position = start;
            var part = voice.AsMemory(read, (int)Math.Clamp(end - start, 0, voice.Length - read));
            read += await samples.ReadAtLeastAsync(part, part.Length, throwOnEndOfStream: false, cancellationToken);
        }

        return voice.AsMemory(0, read);
    }

    private static long PlaceOf(double seconds) => (long)(seconds * VoicePitch.SampleRate) * sizeof(short);
}
