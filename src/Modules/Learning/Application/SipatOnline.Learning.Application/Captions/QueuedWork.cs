using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>The next thing to make: the subtitles of a video in a language, or its dub.</summary>
public sealed record QueuedWork(CaptionJob Job, bool IsDub)
{
    /// <summary>What the queue says it is doing while a dub is made, so the panel can tell it from a translation.</summary>
    public static string Dubbing(string language) => $"dub:{language}";

    /// <summary>A translation is one small request; the rest takes minutes of the machine.</summary>
    public bool IsLight => !IsDub && Job.Language != CaptionLanguages.Portuguese;
}
