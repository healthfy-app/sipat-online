using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>
/// The library in numbers: every video of ours ready to play, those with subtitles by language and state, and how many
/// Portuguese subtitles were asked for by hand and still wait.
/// </summary>
public sealed record CaptionCounts(int Videos, int Asked, IReadOnlyList<CaptionCount> ByStatus)
{
    public int Of(string language, string status) =>
        ByStatus.Where(item => item.Language == language && item.Status == status).Sum(item => item.Videos);

    /// <summary>Made, whether or not they are shown: subtitles turned off were made all the same, they do not wait for the queue.</summary>
    public int Made(string language) => Of(language, CaptionStatus.Ready) + Of(language, CaptionStatus.Disabled);
}
