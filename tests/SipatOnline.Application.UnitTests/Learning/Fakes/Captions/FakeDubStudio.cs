using SipatOnline.Learning.Application.Dubs;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Dubs;

namespace SipatOnline.Application.UnitTests.Learning.Fakes.Captions;

/// <summary>The studio of the dubs: every sentence takes the same time to say, and what was spoken and kept is written down.</summary>
internal sealed class FakeDubStudio : IDubStudio, IDubRecording
{
    public double SecondsPerSentence { get; set; } = 1;

    /// <summary>What goes wrong instead of the voice.</summary>
    public Exception? Wrong { get; set; }

    /// <summary>What happens while the sound is made.</summary>
    public Action? Meanwhile { get; set; }

    public List<(string Text, string Language, string Speaker)> Spoken { get; } = [];

    /// <summary>The sound that was kept: of which video, as which file, and where each sentence went.</summary>
    public (Guid Video, VideoRendition Rendition, IReadOnlyList<DubPlace> Places)? Sound { get; private set; }

    private Guid Video { get; set; }

    /// <summary>"speaker-female", the first of the women's; "speaker-female-2", the second.</summary>
    public string SpeakerOf(DubRole role) => role.Place == 0 ? $"speaker-{role.Voice}" : $"speaker-{role.Voice}-{role.Place + 1}";

    public IDubRecording Record(Guid videoId)
    {
        Video = videoId;
        return this;
    }

    public Task<double> SpeakAsync(string text, string language, string speaker, CancellationToken cancellationToken)
    {
        if (Wrong is not null) throw Wrong;
        Spoken.Add((text, language, speaker));
        return Task.FromResult(SecondsPerSentence);
    }

    public Task KeepAsync(IReadOnlyList<DubPlace> places, VideoRendition rendition, CancellationToken cancellationToken)
    {
        Meanwhile?.Invoke();
        Sound = (Video, rendition, places);
        return Task.CompletedTask;
    }
}
