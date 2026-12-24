using System.Buffers.Binary;
using System.Net;
using System.Text;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Dubs;
using SipatOnline.Learning.Infrastructure.Captions;
using SipatOnline.Learning.Infrastructure.Conversion;
using SipatOnline.Learning.Infrastructure.Dubs;
using SipatOnline.Learning.Infrastructure.Videos;

namespace SipatOnline.IntegrationTests.Learning.Dubs;

/// <summary>The sound of a dub with the real ffmpeg: the voices of the people measured, the sentences spoken and laid over the video.</summary>
public sealed class DubSoundTests : IDisposable
{
    private readonly Guid video = Guid.NewGuid();
    private readonly string root = Directory.CreateTempSubdirectory("dubs").FullName;
    private readonly VideoConversionOptions conversion;
    private readonly FilePlatformCourseVideoStorage storage;
    private readonly StoppableClock clock = new();
    private readonly Beeps voice = new();

    public DubSoundTests()
    {
        conversion = new VideoConversionOptions { WorkPath = Path.Combine(root, "work") };
        storage = new FilePlatformCourseVideoStorage(Path.Combine(root, "videos"), isDevelopment: false);
        // a man speaks for four seconds, and then a woman
        var sound = Path.Combine(root, "sound.wav");
        File.WriteAllBytes(sound, Wave([.. Voices.Speaking(118, 4), .. Voices.Speaking(215, 4)]));
        storage.SaveRenditionAsync(video, VideoRendition.Hd720, sound, default).GetAwaiter().GetResult();
    }

    private FfmpegProbe Probe => new(conversion);

    private FfmpegSound Ffmpeg => new(conversion, Probe);

    private VideoSound Sound => new(storage, new VideoCaptionOptions());

    private SpokenSentences Sentences => new(voice, Probe, new VideoDubOptions(), conversion, clock);

    private string Work => ConversionWorkspace.DubFolder(conversion, video);

    public void Dispose() => Directory.Delete(root, recursive: true);

    [FfmpegFact]
    public async Task The_voice_of_each_person_is_measured_where_they_speak()
    {
        using var http = new HttpClient(new TwoPeople());
        var listener = new WorkersAiSpeakerClient(
            http, new VideoCaptionOptions { AccountId = "acc", ApiToken = "key", AccountsUrl = "https://ai.test" }, new VideoDubOptions(), TimeProvider.System);

        var heard = await new VideoPeople(Sound, Ffmpeg, listener, conversion).ListenAsync(video, default);

        Assert.Equal([new SpeakingTurn(0.1, 3.9, 0), new SpeakingTurn(4.1, 7.9, 1)], heard.Turns);
        Assert.InRange(heard.PitchOf(0)!.Value, 112, 124);
        Assert.InRange(heard.PitchOf(1)!.Value, 205, 225);
        Assert.Equal(["male", "female"], VideoCast.Of(video, heard).People.Select(person => person.Role.Voice));
        Assert.Empty(Directory.GetDirectories(Work));
    }

    [FfmpegFact]
    public async Task A_dub_made_again_only_speaks_what_changed()
    {
        var studio = new DubStudio(voice, Sentences, Ffmpeg, Sound, new VideoDubOptions(), conversion);
        async Task DubAsync(string second)
        {
            var recording = studio.Record(video);
            Assert.InRange(await recording.SpeakAsync("Hola.", "es", "celeste", default), 0.9, 1.1);
            Assert.InRange(await recording.SpeakAsync("Adiós.", "es", second, default), 0.9, 1.1);
            await recording.KeepAsync([new DubPlace(0, 1), new DubPlace(4, 1)], VideoRendition.DubEs, default);
        }

        await DubAsync("estrella");
        await DubAsync("javier");

        Assert.Equal([("Hola.", "celeste"), ("Adiós.", "estrella"), ("Adiós.", "javier")], voice.Spoken);
        Assert.InRange((await Probe.DurationMillisecondsAsync(storage.FindFile(video, VideoRendition.DubEs)!, default))!.Value, 7800, 8300);
        // the sentences stay, and the files of the mixing do not
        Assert.Equal((3, 0), (Directory.GetFiles(Work).Length, Directory.GetDirectories(Work).Length));
    }

    [FfmpegFact]
    public async Task A_sentence_that_came_broken_is_not_kept()
    {
        voice.Broken = true;
        var failure = await Assert.ThrowsAsync<WorkFailedException>(() => Sentences.SpeakAsync(video, "Hola.", "es", "celeste", default));
        Assert.Equal("Não foi possível ler o áudio de uma das falas.", failure.Message);

        voice.Broken = false;
        Assert.InRange((await Sentences.SpeakAsync(video, "Hola.", "es", "celeste", default)).Seconds, 0.9, 1.1);
    }

    [FfmpegFact]
    public async Task The_sentences_of_a_video_nobody_dubs_for_a_week_go_away()
    {
        await Sentences.SpeakAsync(video, "Hola.", "es", "celeste", default);
        clock.GoTo(DateTimeOffset.UtcNow.AddDays(6));
        Sentences.ForgetOld();
        Assert.True(Directory.Exists(Work));

        clock.GoTo(DateTimeOffset.UtcNow.AddDays(8));
        Sentences.ForgetOld();

        Assert.False(Directory.Exists(Work));
    }

    /// <summary>One channel of 16-bit samples, as a .wav file.</summary>
    private static byte[] Wave(short[] samples)
    {
        var size = samples.Length * sizeof(short);
        var file = new byte[44 + size];
        "RIFF"u8.CopyTo(file);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(4), 36 + size);
        "WAVEfmt "u8.CopyTo(file.AsSpan(8));
        int[] format = [16, 0x0001_0001, VoicePitch.SampleRate, VoicePitch.SampleRate * sizeof(short), 0x0010_0002];
        for (var index = 0; index < format.Length; index++) BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(16 + index * 4), format[index]);
        "data"u8.CopyTo(file.AsSpan(36));
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(40), size);
        for (var index = 0; index < samples.Length; index++) BinaryPrimitives.WriteInt16LittleEndian(file.AsSpan(44 + index * 2), samples[index]);
        return file;
    }

    /// <summary>A voice that says every sentence with a second of the same tone.</summary>
    private sealed class Beeps : ISpeechSynthesizer
    {
        public List<(string Text, string Speaker)> Spoken { get; } = [];

        public bool Broken { get; set; }

        public string SpeakerOf(DubRole role) => new VideoDubOptions().SpeakerOf(role);

        public Task SynthesizeAsync(string text, string language, string speaker, string path, CancellationToken cancellationToken)
        {
            Spoken.Add((text, speaker));
            return File.WriteAllBytesAsync(path, Broken ? [1, 2, 3] : Wave(Voices.Speaking(200, 1)), cancellationToken);
        }
    }

    /// <summary>Workers AI hearing person 0 in the first half and person 1 in the second.</summary>
    private sealed class TwoPeople : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """
                    {"result":{"results":{"channels":[{"alternatives":[{"words":[
                      {"start":0.1,"end":3.9,"speaker":0},{"start":4.1,"end":7.9,"speaker":1}]}]}]}}}
                    """,
                    Encoding.UTF8, "application/json")
            });
    }
}
