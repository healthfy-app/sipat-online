using SipatOnline.ArchitectureTests.Scoreboard;

namespace SipatOnline.ArchitectureTests;

/// <summary>
/// A method of the product is read in one go: up to 60 lines, 7 things asked for, 15 decisions and 3 blocks one inside the
/// other. What passes that is more than one thing, and each one gets a name.
/// </summary>
public sealed class MethodShapeTests
{
    [Fact]
    public void Methods_fit_in_60_lines() => Enforce("method-lines", MethodShapes.MaxLines, method => method.Lines);

    [Fact]
    public void Methods_ask_for_up_to_seven_things() => Enforce("method-parameters", MethodShapes.MaxParameters, method => method.Parameters);

    [Fact]
    public void Methods_take_up_to_fifteen_decisions() => Enforce("method-decisions", MethodShapes.MaxDecisions, method => method.Decisions);

    [Fact]
    public void Methods_go_up_to_three_blocks_deep() => Enforce("method-depth", MethodShapes.MaxDepth, method => method.Depth);

    [Fact]
    public void Counts_from_the_name_to_the_last_line()
    {
        var method = Only("/// <summary>One.</summary>\n[Obsolete]\npublic int One(int a, int b)\n{\n    return a + b;\n}");

        Assert.Equal(new MethodShape("One", Lines: 4, Parameters: 2, Decisions: 1, Depth: 0), method);
    }

    [Theory]
    [InlineData("int M(int a) => a;", 1)]
    [InlineData("int M(int a) { if (a > 1 && a < 5) return 1; return a > 9 ? 2 : 3; }", 4)]
    [InlineData("int? M(string? a) => a?.Length ?? 0;", 3)]
    [InlineData("void M(int[] a) { foreach (var b in a) { while (b > 1 || b < 0) { } } }", 4)]
    [InlineData("int M(int a) { switch (a) { case 1: return 1; case 2: return 2; default: return 3; } }", 3)]
    [InlineData("int M(int a) => a switch { 1 => 10, 2 => 20, _ => 0 };", 1)]
    [InlineData("int M(int[] a) => a.Count(b => b > 1 && b < 5);", 2)]
    public void Counts_the_decisions_and_not_the_lines_of_a_table(string code, int decisions) => Assert.Equal(decisions, Only(code).Decisions);

    [Theory]
    [InlineData("void M() { }", 0)]
    [InlineData("void M(int a) { if (a > 1) { a++; } }", 1)]
    [InlineData("void M(int[] a) { foreach (var b in a) { if (b > 1) { try { } finally { } } } }", 3)]
    public void Counts_the_blocks_one_inside_the_other(string code, int depth) => Assert.Equal(depth, Only(code).Depth);

    [Fact]
    public void The_value_a_property_is_born_with_is_data()
    {
        Assert.Empty(MethodShapes.In("class A { public int[] Table { get; } = [1, 2]; }"));
        Assert.Equal(2, Only("public int Total => Rows is null ? 0 : 1;").Decisions);
    }

    [Fact]
    public void Reads_the_whole_product() => Assert.NotEmpty(MethodShapes.Above(MethodShapes.MaxLines / 2, method => method.Lines));

    private static MethodShape Only(string member) => Assert.Single(MethodShapes.In($"class A\n{{\n{member}\n}}"));

    private static void Enforce(string rule, int limit, Func<MethodShape, int> measure) =>
        ScoreboardFile.Load().Enforce(rule, MethodShapes.Above(limit, measure), limit);
}
