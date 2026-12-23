namespace SipatOnline.Infrastructure.Persistence;

/// <summary>
/// What an adapter does only once its change is in the database, as forgetting what a cache kept of it. Forgotten before the
/// commit, another request could read the old value and keep it again.
/// </summary>
public sealed class AfterCommit(PlatformDbContext db)
{
    private readonly List<Action> waiting = [];

    /// <summary>Right after the commit of the transaction open now, or at once when none is. A change taken back never runs it.</summary>
    public void Run(Action action)
    {
        if (db.Database.CurrentTransaction is null) action();
        else waiting.Add(action);
    }

    internal void Committed()
    {
        var ready = waiting.ToArray();
        waiting.Clear();
        foreach (var action in ready) action();
    }

    internal void TakenBack() => waiting.Clear();
}
