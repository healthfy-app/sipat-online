using System.Security.Cryptography;
using System.Text;
using SipatOnline.Learning.Application;

namespace SipatOnline.Learning.Infrastructure.Dubs;

/// <summary>
/// The sentences the voices spoke for each video, kept for some days in its work folder: a voice is paid for by the character.
/// A dub left halfway (the allocation of the day ran out, a new version went up) goes on from where it stopped, and one made
/// again, because a person got another voice, only speaks what changed.
/// </summary>
public sealed class SpokenSentences(
    ISpeechSynthesizer voice, FfmpegProbe probe, VideoDubOptions options, VideoConversionOptions conversion, TimeProvider clock)
{
    /// <summary>The sentence in that voice, spoken now or before.</summary>
    public async Task<SpokenSentence> SpeakAsync(Guid videoId, string text, string language, string speaker, CancellationToken cancellationToken)
    {
        var folder = Directory.CreateDirectory(ConversionWorkspace.DubFolder(conversion, videoId)).FullName;
        var path = Path.Combine(folder, NameOf(text, language, speaker));
        if (!File.Exists(path))
        {
            // moved only when whole: a try that stops in the middle leaves nothing to be taken for a sentence
            var part = path + ".part";
            await voice.SynthesizeAsync(text, language, speaker, part, cancellationToken);
            File.Move(part, path, overwrite: true);
        }

        if (await probe.DurationMillisecondsAsync(path, cancellationToken) is { } milliseconds) return new SpokenSentence(path, milliseconds / 1000.0);

        // stopped in the middle, it is the reading that did not finish, not the sentence that is bad
        cancellationToken.ThrowIfCancellationRequested();
        File.Delete(path);
        throw new WorkFailedException(CaptionEngineErrors.SpokenUnreadable);
    }

    /// <summary>The videos nobody dubbed for longer than <see cref="VideoDubOptions.SpokenKept"/> lose theirs.</summary>
    public void ForgetOld()
    {
        var dubs = new DirectoryInfo(ConversionWorkspace.DubsFolder(conversion));
        if (!dubs.Exists) return;

        var oldest = (clock.GetUtcNow() - options.SpokenKept).UtcDateTime;
        foreach (var video in dubs.GetDirectories().Where(video => video.LastWriteTimeUtc < oldest))
            ConversionWorkspace.TryDeleteFolder(video.FullName);
    }

    private static string NameOf(string text, string language, string speaker) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{language}\n{speaker}\n{text}"))) + ".mp3";
}
