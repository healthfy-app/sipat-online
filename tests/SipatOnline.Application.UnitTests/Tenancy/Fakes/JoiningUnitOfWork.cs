using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>
/// Notes "begin" and "commit" in the journal, as <see cref="FakeUnitOfWork"/>. One opened while another is open joins it, as in
/// the database, and notes nothing: the journal says what is one transaction and what is not.
/// </summary>
internal sealed class JoiningUnitOfWork(List<string> journal) : IApplicationUnitOfWork
{
    private readonly List<string> journal = journal;
    private bool isOpen;

    public Task<IApplicationTransaction> BeginTransactionAsync(CancellationToken cancellationToken)
    {
        if (isOpen) return Task.FromResult<IApplicationTransaction>(new Joined());
        isOpen = true;
        journal.Add("begin");
        return Task.FromResult<IApplicationTransaction>(new Transaction(this));
    }

    private sealed class Transaction(JoiningUnitOfWork work) : IApplicationTransaction
    {
        public Task CommitAsync(CancellationToken cancellationToken)
        {
            work.journal.Add("commit");
            return Task.CompletedTask;
        }

        public ValueTask DisposeAsync()
        {
            work.isOpen = false;
            return ValueTask.CompletedTask;
        }
    }

    private sealed class Joined : IApplicationTransaction
    {
        public Task CommitAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
