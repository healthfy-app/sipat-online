namespace SipatOnline.Learning.Infrastructure.Quality;

/// <summary>The sessions of one group, as PostgreSQL adds them up.</summary>
internal sealed class SessionGroup<TKey>
{
    public TKey Key { get; set; } = default!;

    public SessionTotals Totals { get; set; } = new();
}
