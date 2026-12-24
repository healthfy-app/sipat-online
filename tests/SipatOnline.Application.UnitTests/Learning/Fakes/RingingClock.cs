namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>A clock the test moves by hand, timers included: one rings when the time that passed reaches it, and never by itself.</summary>
internal sealed class RingingClock(DateTimeOffset start) : TimeProvider
{
    private readonly TaskCompletionSource running = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource stopped = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly List<Timer> timers = [];

    public DateTimeOffset Now { get; set; } = start;

    public override DateTimeOffset GetUtcNow() => Now;

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = new Timer(this, () => callback(state), Now + dueTime, period);
        lock (timers) timers.Add(timer);
        running.TrySetResult();
        return timer;
    }

    /// <summary>Time passes for the timers too, once there is one.</summary>
    public async Task PassAsync(TimeSpan time)
    {
        await running.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Now += time;
        Timer[] all;
        lock (timers) all = [.. timers];
        foreach (var timer in all) timer.RingIfDue();
    }

    /// <summary>Whoever had a timer left it.</summary>
    public Task StoppedAsync() => stopped.Task.WaitAsync(TimeSpan.FromSeconds(10));

    private sealed class Timer(RingingClock clock, Action ring, DateTimeOffset due, TimeSpan period) : ITimer
    {
        private DateTimeOffset next = due;

        public void RingIfDue()
        {
            if (clock.Now < next) return;
            next = clock.Now + period;
            ring();
        }

        public bool Change(TimeSpan dueTime, TimeSpan period) => throw new NotSupportedException();

        public void Dispose()
        {
            lock (clock.timers) clock.timers.Remove(this);
            clock.stopped.TrySetResult();
        }

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
