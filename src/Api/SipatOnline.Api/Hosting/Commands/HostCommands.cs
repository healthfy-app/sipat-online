namespace SipatOnline.Api.Hosting.Commands;

/// <summary>
/// What the API does once, asked on the command line, in place of serving: the deploy prepares the database, and whoever
/// runs the platform moves or queues the videos. The first of these found among the arguments runs, and the process ends.
/// </summary>
internal static class HostCommands
{
    private static readonly IReadOnlyList<(string Argument, Func<IServiceProvider, CancellationToken, Task<int>> Run)> Known =
    [
        (InitializeDatabaseCommand.Argument, InitializeDatabaseCommand.RunAsync),
        (CopyVideosToR2Command.Argument, CopyVideosToR2Command.RunAsync),
        (ConvertCatalogVideosCommand.Argument, ConvertCatalogVideosCommand.RunAsync),
    ];

    /// <summary>Whether a command was asked, and so ran: its exit code is the process's, which has nothing left to do.</summary>
    public static async Task<bool> RunCommandAsync(this WebApplication app, string[] arguments)
    {
        var asked = Known.FirstOrDefault(command => arguments.Contains(command.Argument, StringComparer.Ordinal));
        if (asked.Run is null) return false;

        await using var scope = app.Services.CreateAsyncScope();
        Environment.ExitCode = await asked.Run(scope.ServiceProvider, CancellationToken.None);
        return true;
    }
}
