using System.Text.RegularExpressions;
using SipatOnline.ArchitectureTests.Scoreboard;
using Xunit.Abstractions;

namespace SipatOnline.ArchitectureTests;

/// <summary>
/// A route file reaches the data through a use case, never through the database context. The files that still do are
/// listed in the scoreboard and may only shrink; any other route file starts and stays at zero.
/// </summary>
public sealed class EndpointDatabaseTests(ITestOutputHelper output)
{
    [Fact]
    public void Endpoint_files_do_not_start_or_grow_their_use_of_the_database_context()
    {
        var current = RepositoryFiles.Source(".cs")
            .Where(path => path.Contains("/Endpoints/", StringComparison.Ordinal))
            .Select(path => (Path: path, Uses: Regex.Count(RepositoryFiles.Read(path), @"\bPlatformDbContext\b")))
            .Where(item => item.Uses > 0)
            .ToDictionary(item => item.Path, item => item.Uses);

        ScoreboardFile.Load().Enforce("endpoint-database", current, limit: 0, output);
    }
}
