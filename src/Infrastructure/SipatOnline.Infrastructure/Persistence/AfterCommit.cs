using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace SipatOnline.Infrastructure.Persistence;

/// <summary>
/// What an adapter does only once its change is in the database, as forgetting what a cache kept of it. Forgotten before the
/// commit, another request could read the old value and keep it again. It hears every transaction of the request's context,
/// whoever opened it.
/// </summary>
public sealed class AfterCommit : DbTransactionInterceptor
{
    private readonly List<Action> waiting = [];
    private DbContext? context;

    /// <summary>Right after the commit of the transaction open now, or at once when none is. A change taken back never runs it.</summary>
    public void Run(Action action)
    {
        if (context?.Database.CurrentTransaction is null) action();
        else waiting.Add(action);
    }

    public override DbTransaction TransactionStarted(DbConnection connection, TransactionEndEventData eventData, DbTransaction result)
    {
        Started(eventData.Context);
        return result;
    }

    public override ValueTask<DbTransaction> TransactionStartedAsync(
        DbConnection connection, TransactionEndEventData eventData, DbTransaction result, CancellationToken cancellationToken = default)
    {
        Started(eventData.Context);
        return ValueTask.FromResult(result);
    }

    public override void TransactionCommitted(DbTransaction transaction, TransactionEndEventData eventData) => Committed();

    public override Task TransactionCommittedAsync(
        DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        Committed();
        return Task.CompletedTask;
    }

    /// <summary>What still waited was of a transaction that ended without its commit.</summary>
    private void Started(DbContext? changing)
    {
        context = changing;
        waiting.Clear();
    }

    private void Committed()
    {
        var ready = waiting.ToArray();
        waiting.Clear();
        foreach (var action in ready) action();
    }
}
