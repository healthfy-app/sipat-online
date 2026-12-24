using System.Text.RegularExpressions;
using SipatOnline.ArchitectureTests.Scoreboard;

namespace SipatOnline.ArchitectureTests;

/// <summary>
/// An address of the API is written by the route that has it. When it is part of what a use case answers, it is in a file of its
/// own, named …Address.cs or …Addresses.cs, and nowhere else: in the middle of a rule, a route that changes leaves it behind.
/// </summary>
public sealed partial class ApiAddressTests
{
    [Fact]
    public void Addresses_of_the_api_are_written_by_the_routes_or_in_their_own_file()
    {
        var found = RepositoryFiles.Source(".cs")
            .Where(path => !path.StartsWith("src/Api/", StringComparison.Ordinal) && !path.Contains(".Endpoints/", StringComparison.Ordinal))
            .Where(path => !path.EndsWith("Address.cs", StringComparison.Ordinal) && !path.EndsWith("Addresses.cs", StringComparison.Ordinal))
            .Where(path => RepositoryFiles.Read(path).Split('\n').Any(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal) && Address().IsMatch(line)));

        Assert.Empty(found);
    }

    [GeneratedRegex("\"[^\"]*/api/")]
    private static partial Regex Address();
}
