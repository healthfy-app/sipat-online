using System.Diagnostics;

namespace SipatOnline.IntegrationTests.Support;

/// <summary>
/// Waits for what happens by itself, looking until it did: a pause of a fixed length is too short on a busy machine and too long
/// on a free one. The limit only stops a test that would never end.
/// </summary>
internal static class Eventually
{
    public static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);

    public static async Task TrueAsync(Func<Task<bool>> happened, string otherwise)
    {
        var watch = Stopwatch.StartNew();
        while (!await happened())
        {
            Assert.True(watch.Elapsed < Limit, otherwise);
            await Task.Delay(50);
        }
    }

    /// <summary>The cancellation came, as whoever holds the token sees it.</summary>
    public static async Task CancelledAsync(CancellationToken token)
    {
        var cancelled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var registration = token.Register(() => cancelled.TrySetResult());
        await cancelled.Task.WaitAsync(Limit);
    }
}
