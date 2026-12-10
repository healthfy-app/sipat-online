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

/// <summary>Where each spoken sentence goes, so the voice keeps to the picture.</summary>
public static class DubTiming
{
    /// <summary>The breath between two sentences.</summary>
    private const double Gap = 0.05;

    /// <summary>
    /// Each sentence starts where the original one does. One that is longer than its room (until the next sentence
    /// starts) is played faster, up to <paramref name="maximumSpeed"/>; what still does not fit pushes the next one.
    /// </summary>
    public static IReadOnlyList<(double Start, double Tempo)> Plan(
        IReadOnlyList<CaptionSentence> sentences, IReadOnlyList<double> durations, double maximumSpeed)
    {
        var plan = new List<(double, double)>(sentences.Count);
        var cursor = 0.0;
        for (var index = 0; index < sentences.Count; index++)
        {
            var start = Math.Max(sentences[index].Start, cursor);
            var until = index < sentences.Count - 1 ? sentences[index + 1].Start : double.MaxValue;
            var room = until - start - Gap;
            var tempo = room <= 0 ? maximumSpeed : Math.Clamp(durations[index] / room, 1.0, maximumSpeed);
            plan.Add((start, tempo));
            cursor = start + durations[index] / tempo + Gap;
        }

        return plan;
    }

    /// <summary>The ffmpeg filter that lowers the original (input 0) and lays every clip (inputs 1..n) on it.</summary>
    public static string Filter(IReadOnlyList<DubClip> clips, double originalVolume)
    {
        const string Shape = "aresample=44100,aformat=sample_fmts=fltp:channel_layouts=stereo";
        var filter = new StringBuilder();
        filter.Append(CultureInfo.InvariantCulture, $"[0:a]{Shape},volume={originalVolume:0.###}[bg];");
        for (var index = 0; index < clips.Count; index++)
        {
            var delay = (long)Math.Round(clips[index].Start * 1000);
            filter.Append(CultureInfo.InvariantCulture, $"[{index + 1}:a]{Shape},atempo={clips[index].Tempo:0.###},adelay={delay}:all=1[d{index}];");
        }

        filter.Append("[bg]");
        for (var index = 0; index < clips.Count; index++) filter.Append(CultureInfo.InvariantCulture, $"[d{index}]");
        filter.Append(CultureInfo.InvariantCulture, $"amix=inputs={clips.Count + 1}:duration=first:normalize=0:dropout_transition=0[out]");
        return filter.ToString();
    }
}
