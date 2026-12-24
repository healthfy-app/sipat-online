using System.Threading.Channels;
using SipatOnline.Learning.Application.Conversion;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The renewals of a lease, answered as the test says, and what was reported of them: they run on their own, so the test waits for each.</summary>
internal sealed class FakeLeaseRenewal : ILeaseRenewal, ILeaseLog
{
    private readonly Channel<string> happened = Channel.CreateUnbounded<string>();

    /// <summary>What the next renewals say: the job is still this instance's, or it is not.</summary>
    public Func<CancellationToken, Task<bool>> Answer { get; set; } = _ => Task.FromResult(true);

    /// <summary>What happened and no test has waited for.</summary>
    public int Unread => happened.Reader.Count;

    /// <summary>The next thing that happens; one that never does fails the test instead of holding it.</summary>
    public Task<string> NextAsync() => happened.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));

    public Task<bool> RenewAsync(Guid jobId, DateTimeOffset until, CancellationToken cancellationToken)
    {
        happened.Writer.TryWrite($"until {until:HH:mm:ss}");
        return Answer(cancellationToken);
    }

    public void NoLongerOwned(Guid jobId) => happened.Writer.TryWrite("no longer owned");

    public void Expired(Guid jobId, Exception exception) => happened.Writer.TryWrite("expired");

    public void NotRenewed(Guid jobId, Exception exception) => happened.Writer.TryWrite("not renewed");
}
