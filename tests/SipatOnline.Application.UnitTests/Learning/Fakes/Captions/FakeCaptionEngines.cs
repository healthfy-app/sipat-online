using SipatOnline.Learning.Application.Captions.Translations;
using SipatOnline.Learning.Application.Captions.Work;
using SipatOnline.Learning.Domain.Captions;

namespace SipatOnline.Application.UnitTests.Learning.Fakes.Captions;

/// <summary>Who hears the videos and who translates: every video says the same, and a translation is each sentence with its language in front.</summary>
internal sealed class FakeCaptionEngines : IVideoSpeech, ICaptionTranslators, ITextTranslator
{
    /// <summary>What every video says, one second a word.</summary>
    public string Said { get; set; } = "Bom dia.";

    /// <summary>What goes wrong instead.</summary>
    public Exception? Wrong { get; set; }

    /// <summary>What happens while the engine works.</summary>
    public Action? Meanwhile { get; set; }

    /// <summary>The sentences sent to be translated.</summary>
    public List<string> Sent { get; } = [];

    public ITextTranslator For(string language) => this;

    public Task<HeardSpeech> ListenAsync(Guid videoId, CancellationToken cancellationToken)
    {
        Work();
        var words = Said.Split(' ').Select((word, second) => new SpeechWord(word, second, second + 1)).ToArray();
        return Task.FromResult(new HeardSpeech([[new SpeechSegment(0, words.Length, Said, 0, 0, 1, words)]], PieceSeconds: 600));
    }

    public Task<TranslatedText> TranslateAsync(IReadOnlyList<string> sentences, string language, CancellationToken cancellationToken)
    {
        Work();
        Sent.AddRange(sentences);
        return Task.FromResult(new TranslatedText([.. sentences.Select(sentence => $"({language}) {sentence}")], $"{language}-engine"));
    }

    private void Work()
    {
        Meanwhile?.Invoke();
        if (Wrong is not null) throw Wrong;
    }
}
