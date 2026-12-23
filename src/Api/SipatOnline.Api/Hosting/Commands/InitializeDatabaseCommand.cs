using SipatOnline.Infrastructure.Persistence;


namespace SipatOnline.Api.Hosting.Commands;

/// <summary>The migrations and what each module starts with: the deploy runs it before the new version serves.</summary>
internal static class InitializeDatabaseCommand
{
    public const string Argument = "--initialize-database";

    public static async Task<int> RunAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        await services.GetRequiredService<DatabaseInitializer>().InitializeAsync(cancellationToken);
        return 0;
    }
}
