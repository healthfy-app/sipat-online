namespace SipatOnline.ArchitectureTests.Scoreboard;

/// <summary>The pieces every ratchet relies on: the same count on Windows and Linux, and a clear verdict per key.</summary>
public sealed class ScoreboardTests
{
    [Fact]
    public void Counts_lines_alike_with_crlf_and_lf()
    {
        Assert.Equal(2, RepositoryFiles.CountLines("a\r\nb\r\n"));
        Assert.Equal(2, RepositoryFiles.CountLines("a\nb\n"));
        Assert.Equal(2, RepositoryFiles.CountLines("a\nb"));
        Assert.Equal(0, RepositoryFiles.CountLines(""));
    }

    [Theory]
    [InlineData("src/Web/SipatOnline.Web/node_modules/react/index.ts", true)]
    [InlineData("src/Api/SipatOnline.Api/bin/Release/net10.0/Program.cs", true)]
    [InlineData("src/Infrastructure/SipatOnline.Infrastructure/obj/Debug/Generated.cs", true)]
    [InlineData("src/Web/SipatOnline.Web/dist/assets/index.ts", true)]
    [InlineData("src/Api/SipatOnline.Api/Program.cs", false)]
    public void Skips_generated_folders(string path, bool generated) =>
        Assert.Equal(generated, RepositoryFiles.IsGenerated(path));

    [Fact]
    public void Source_paths_are_relative_with_forward_slashes()
    {
        var paths = RepositoryFiles.Source(".cs");

        Assert.Contains("src/Api/SipatOnline.Api/Program.cs", paths);
        Assert.All(paths, path => Assert.DoesNotContain('\\', path));
        Assert.DoesNotContain(paths, RepositoryFiles.IsGenerated);
    }

    [Fact]
    public void Compare_tells_new_worse_better_and_gone()
    {
        var board = ScoreboardFile.Parse("# comment\nrule\ta.cs\t10\nrule\tb.cs\t10\nrule\tc.cs\t10\nother\ta.cs\t99\n");

        var (worse, better) = board.Compare("rule", new Dictionary<string, int> { ["a.cs"] = 11, ["b.cs"] = 9, ["d.cs"] = 5, ["e.cs"] = 3 }, limit: 3);

        Assert.Equal(new[] { "rule: a.cs subiu de 10 para 11", "rule: d.cs é novo, com 5 (o limite é 3)" }, worse);
        Assert.Equal(new[] { "rule: b.cs desceu de 10 para 9; baixe a linha", "rule: c.cs saiu da lista; apague a linha" }, better);
    }

    [Fact]
    public void A_drop_a_move_or_an_empty_scan_fails_until_the_lines_follow()
    {
        var board = ScoreboardFile.Parse("rule\ta.cs\t10\nrule\tb.cs\t10\n");

        Assert.Null(board.Verdict("rule", new Dictionary<string, int> { ["a.cs"] = 10, ["b.cs"] = 10 }, limit: 3));

        var dropped = board.Verdict("rule", new Dictionary<string, int> { ["a.cs"] = 9, ["b.cs"] = 10 }, limit: 3);
        Assert.Contains("a.cs desceu de 10 para 9", dropped);
        Assert.Contains("rule\ta.cs\t9", dropped);

        var moved = board.Verdict("rule", new Dictionary<string, int> { ["a.cs"] = 10, ["c.cs"] = 10 }, limit: 3);
        Assert.Contains("b.cs saiu da lista", moved);
        Assert.Contains("c.cs é novo", moved);
        Assert.Contains("rule\tc.cs\t10", moved);

        Assert.NotNull(board.Verdict("rule", new Dictionary<string, int>(), limit: 3));
    }
}
