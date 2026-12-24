namespace SipatOnline.Learning.Application.Captions.Work;

/// <summary>
/// One try of the queue: it shows in the panel while it lasts, and what goes wrong is kept with the video instead of
/// stopping the queue.
/// </summary>
public sealed class QueueTry(VideoCaptionActivity activity, TimeProvider clock)
{
    /// <param name="failed">Keeps the reason. Not called when the engine said "not now" (it is not the video's fault: it
    /// stays in the queue without spending an attempt) nor when the API is stopping: both go up.</param>
    public async Task RunAsync(Guid videoId, string doing, Func<Task> make, Func<Exception, Task> failed, CancellationToken cancellationToken)
    {
        activity.Start(new QueueRun(videoId, clock.GetUtcNow(), doing));
        try
        {
            await make();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is not EngineBusyException)
        {
            await failed(exception);
        }
        finally
        {
            activity.Stop(videoId);
        }
    }
}
