namespace SipatOnline.Learning.Application.Videos;

/// <summary>What is put on many videos at once and what is taken off them. Anything else they have stays as it was.</summary>
public sealed record BulkVideoChange(IReadOnlyList<Guid> VideoIds, IReadOnlyList<Guid> Add, IReadOnlyList<Guid> Remove)
{
    /// <summary>The change as it was asked for, with each id once.</summary>
    public static BulkVideoChange Of(IEnumerable<Guid>? videoIds, IEnumerable<Guid>? add, IEnumerable<Guid>? remove) =>
        new([.. (videoIds ?? []).Distinct()], [.. (add ?? []).Distinct()], [.. (remove ?? []).Distinct()]);
}
