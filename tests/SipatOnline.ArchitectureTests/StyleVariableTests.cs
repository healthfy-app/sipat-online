using System.Text.RegularExpressions;
using SipatOnline.ArchitectureTests.Scoreboard;

namespace SipatOnline.ArchitectureTests;

/// <summary>
/// A variable of the styles is one name written in two places, and nothing complains when only one of them changes: the
/// screen goes on with the default colour, and a company loses its own. What is set has somebody who reads it, and what is
/// read has somebody who sets it.
/// </summary>
public sealed partial class StyleVariableTests
{
    [Fact]
    public void Every_variable_set_is_read_and_every_one_read_is_set()
    {
        var files = RepositoryFiles.Source(".css", ".ts", ".tsx")
            .Where(path => path.StartsWith("src/Web/SipatOnline.Web/src/", StringComparison.Ordinal) && !path.Contains(".test.", StringComparison.Ordinal))
            .Select(path => (Name: Path.GetFileName(path), Code: Comment().Replace(RepositoryFiles.Read(path), ""))).ToList();
        var set = files.SelectMany(file => Set(file.Code).Select(name => (file.Name, Variable: name))).ToLookup(item => item.Variable, item => item.Name);
        var read = files.SelectMany(file => Read(file.Code).Select(name => (file.Name, Variable: name))).ToLookup(item => item.Variable, item => item.Name);

        // what the theme gives is read by its class (--color-ink is bg-ink)
        Assert.Equal([], set.Where(item => !read.Contains(item.Key) && !OfTheTheme().IsMatch(item.Key)).Select(item => $"{item.Key} ({item.First()}) ninguém lê"));
        Assert.Equal([], read.Where(item => !set.Contains(item.Key) && !OfALibrary().IsMatch(item.Key)).Select(item => $"{item.Key} ({item.First()}) ninguém grava"));
    }

    [Theory]
    [InlineData("return { '--brand-soft': soft };", "--brand-soft", null)]
    [InlineData("style={{ ['--length' as string]: 12 }}", "--length", null)]
    [InlineData("scene.style.setProperty('--lens-x', x)", "--lens-x", null)]
    [InlineData("[data-portal='learner'] { --ink: var(--color-forest); }", "--ink", "--color-forest")]
    [InlineData("'[--ink:var(--color-forest)]'", "--ink", "--color-forest")]
    [InlineData("'bg-(--stand-base) text-black'", null, "--stand-base")]
    [InlineData("'bg-(image:--cover)'", null, "--cover")]
    [InlineData("'shadow-[0_0_0_4px_--alpha(var(--color-ink)/12%)]'", null, "--color-ink")]
    public void A_variable_set_is_told_from_one_read(string code, string? set, string? read)
    {
        Assert.Equal(set is null ? [] : [set], Set(code));
        Assert.Equal(read is null ? [] : [read], Read(code));
    }

    private static IEnumerable<string> Set(string code) => Names(Setting(), code);

    private static IEnumerable<string> Read(string code) => Names(Reading(), code);

    private static IEnumerable<string> Names(Regex form, string code) => form.Matches(code).Select(match => match.Groups["name"].Value).Distinct();

    /// <summary>In a stylesheet or a class ([--ink:…]), as a property of a style, or by setProperty.</summary>
    [GeneratedRegex("""(?:(?<=[\s{;\[])(?<name>--[a-zA-Z][\w-]*)\s*:)|(?:['"`](?<name>--[a-zA-Z][\w-]*)['"`](?:\s+as\s+\w+)?\]?\s*:)|(?:setProperty\(\s*['"`](?<name>--[a-zA-Z][\w-]*))""")]
    private static partial Regex Setting();

    /// <summary>By var(…), in the short form of a class (bg-(--ink), bg-(image:--cover)), or by getPropertyValue.</summary>
    [GeneratedRegex("""\(\s*(?:[a-z-]+:)?(?<name>--[a-zA-Z][\w-]*)(?!\()|getPropertyValue\(\s*['"`](?<name>--[a-zA-Z][\w-]*)""")]
    private static partial Regex Reading();

    [GeneratedRegex("^--(?:color|font|text|leading|tracking|radius|shadow|ease|animate|background-image)-")]
    private static partial Regex OfTheTheme();

    [GeneratedRegex("^--(?:tw-.*|radix-.*|spacing|color-white|color-black)$")]
    private static partial Regex OfALibrary();

    [GeneratedRegex(@"/\*[\s\S]*?\*/|(?<!:)//[^\n]*")]
    private static partial Regex Comment();
}
