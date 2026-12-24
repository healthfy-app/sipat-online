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
    public void Addresses_of_the_api_are_written_by_the_routes_or_in_their_own_file() => Assert.DoesNotContain(
        RepositoryFiles.Source(".cs")
            .Where(path => !path.StartsWith("src/Api/", StringComparison.Ordinal) && !path.Contains(".Endpoints/", StringComparison.Ordinal))
            .Where(path => !path.EndsWith("Address.cs", StringComparison.Ordinal) && !path.EndsWith("Addresses.cs", StringComparison.Ordinal)),
        path => IsWrittenIn(RepositoryFiles.Read(path)));

    [Theory]
    [InlineData("""var address = "/api/admin/x";""")]
    [InlineData("""var address = "api/admin/x";""")]
    [InlineData("""var address = "/api" + "/admin/x";""")]
    [InlineData("""var address = $"{origin}/api/admin/{id}";""")]
    [InlineData("var page = \"\"\"\n    <a href=\"/api/admin/x\">\n    \"\"\";")]
    public void No_way_of_writing_one_goes_unseen(string code) => Assert.True(IsWrittenIn(code));

    [Theory]
    [InlineData("""var other = "https://api.example.com/v3";""")]
    [InlineData("// the route is \"/api/admin/x\"")]
    public void What_is_not_one_is_left_alone(string code) => Assert.False(IsWrittenIn(code));

    private static bool IsWrittenIn(string code) => Text().Matches(Comment().Replace(code, string.Empty)).Any(text => Address().IsMatch(text.Value));

    [GeneratedRegex(@"^\s*//.*$", RegexOptions.Multiline)]
    private static partial Regex Comment();

    /// <summary>What is between quotes, of one line or of many.</summary>
    [GeneratedRegex("\"\"\"[\\s\\S]*?\"\"\"|\"(?:[^\"\\\\\n]|\\\\.)*\"")]
    private static partial Regex Text();

    [GeneratedRegex(@"/api(?![\w.-])|(?<![\w./-])api/")]
    private static partial Regex Address();
}
