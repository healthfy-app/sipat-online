namespace SipatOnline.Learning.Infrastructure.Dubs;

/// <summary>Who speaks a sentence. One voice engine today (Aura-2 on Workers AI); another plugs in here.</summary>
public interface ISpeechSynthesizer
{
    /// <summary>The name of the speaker who plays a role.</summary>
    string SpeakerOf(DubRole role);

    /// <summary>Writes the <paramref name="text"/> spoken by <paramref name="speaker"/> to <paramref name="path"/> as mp3.</summary>
    Task SynthesizeAsync(string text, string language, string speaker, string path, CancellationToken cancellationToken);
}
