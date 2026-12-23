namespace SipatOnline.Api.Middleware;

/// <summary>
/// A person who leaves the page, changes screen or loses the network while a request is running cancels it: the work
/// throws <see cref="OperationCanceledException"/> on the way out. That is not a fault of the server, but without this
/// it reached the request log as "responded 500" at Error level, and on a full day those made up nearly every error of
/// the dashboard, hiding the real ones. Here it becomes 499 (the code nginx uses for "the client closed the
/// connection"), which the request log writes at Information. Any other exception goes on as before.
/// </summary>
internal sealed class ClientAbortMiddleware(RequestDelegate next)
{
    private const int ClientClosedRequest = 499;

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            if (!context.Response.HasStarted)
            {
                context.Response.StatusCode = ClientClosedRequest;
            }
        }
    }
}
