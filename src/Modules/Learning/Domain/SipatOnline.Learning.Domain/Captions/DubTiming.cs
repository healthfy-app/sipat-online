using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Domain.Captions;

/// <summary>Where each spoken sentence goes, so the voice keeps to the picture.</summary>
public static class DubTiming
{
    /// <summary>The breath between two sentences.</summary>
    private const double Gap = 0.05;

    /// <summary>
    /// Each sentence starts where the original one does. One that is longer than its room (until the next sentence
    /// starts) is played faster, up to <paramref name="maximumSpeed"/>; what still does not fit pushes the next one.
    /// </summary>
    public static IReadOnlyList<DubPlace> Plan(
        IReadOnlyList<CaptionSentence> sentences, IReadOnlyList<double> durations, double maximumSpeed)
    {
        var plan = new List<DubPlace>(sentences.Count);
        var cursor = 0.0;
        for (var index = 0; index < sentences.Count; index++)
        {
            var start = Math.Max(sentences[index].Start, cursor);
            var until = index < sentences.Count - 1 ? sentences[index + 1].Start : double.MaxValue;
            var room = until - start - Gap;
            var tempo = room <= 0 ? maximumSpeed : Math.Clamp(durations[index] / room, 1.0, maximumSpeed);
            plan.Add(new DubPlace(start, tempo));
            cursor = start + durations[index] / tempo + Gap;
        }

        return plan;
    }
}
