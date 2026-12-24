using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Learning.Application.Videos;

/// <summary>One of the videos a <see cref="BulkVideoChange"/> changed: what came in for it and what left.</summary>
public sealed record ChangedVideo(Guid VideoId, IReadOnlyList<Guid> Added, IReadOnlyList<Guid> Removed)
{
    /// <summary>Nothing came in and nothing left.</summary>
    public bool IsSame => Added.Count == 0 && Removed.Count == 0;

    /// <summary>For the history: every id, after "+" when it came in and "-" when it left, or only how many when they do not fit.</summary>
    public string Told()
    {
        var each = string.Join(' ', Added.Select(id => $"+{id:D}").Concat(Removed.Select(id => $"-{id:D}")));
        return each.Length <= AuditRecord.MaximumDetailLength ? each : $"+{Added.Count} -{Removed.Count}";
    }
}
