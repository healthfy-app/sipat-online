using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.Extensions.Logging;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>Who speaks a sentence. One voice engine today (Aura-2 on Workers AI); another plugs in here.</summary>
public interface ISpeechSynthesizer
{
    /// <summary>The name of the speaker behind a voice ("female" or "male").</summary>
    string SpeakerOf(string voice);

    /// <summary>Writes the <paramref name="text"/> spoken by <paramref name="speaker"/> to <paramref name="path"/> as mp3.</summary>
    Task SynthesizeAsync(string text, string language, string speaker, string path, CancellationToken cancellationToken);
}
