namespace SipatOnline.Learning.Infrastructure;

/// <summary>
/// The rows of one kind a request read or added, by video and language, each beside what the rules work on. The save writes the
/// changes back to the rows, which the context follows, so only the columns that changed are updated.
/// </summary>
internal sealed class FollowedRows<TRow, TKept>(Func<TRow, TKept> read, Action<TKept, TRow> write)
    where TRow : class
    where TKept : class
{
    private readonly Dictionary<(Guid VideoId, string Language), (TKept Kept, TRow Row)> followed = [];

    /// <summary>What was already read or added; null when it was not.</summary>
    public TKept? Find(Guid videoId, string language) => followed.GetValueOrDefault((videoId, language)).Kept;

    public TKept Follow(Guid videoId, string language, TRow row)
    {
        var kept = read(row);
        Follow(videoId, language, kept, row);
        return kept;
    }

    public void Follow(Guid videoId, string language, TKept kept, TRow row) => followed[(videoId, language)] = (kept, row);

    public void WriteBack()
    {
        foreach (var (kept, row) in followed.Values) write(kept, row);
    }
}
