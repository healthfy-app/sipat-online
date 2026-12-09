using SipatOnline.ArchitectureTests.Scoreboard;
using Xunit.Abstractions;

namespace SipatOnline.ArchitectureTests;

/// <summary>
/// No new giant files: a new file stays within 300 lines and holds one type, and the big files of today may only
/// shrink. The hardcoded values are counted and printed; each count becomes a ratchet when its replacement exists.
/// </summary>
public sealed class CodeHygieneTests(ITestOutputHelper output)
{
    [Fact]
    public void New_files_stay_within_300_lines_and_big_files_do_not_grow() =>
        ScoreboardFile.Load().Enforce("file-lines", CodeHygieneRules.FileLines(), CodeHygieneRules.MaxLines, output);

    [Fact]
    public void New_files_hold_one_type_and_mixed_files_gain_none() =>
        ScoreboardFile.Load().Enforce("file-types", CodeHygieneRules.FileTypes(), limit: 1, output);

    [Fact]
    public void Prints_what_is_still_hardcoded()
    {
        var report = CodeHygieneRules.ReportOnly();

        Assert.Equal(new[] { "colors", "messages", "plan-names", "tenant-filters", "timespans", "urls" }, report.Keys.Order(StringComparer.Ordinal));
        foreach (var (rule, files) in report.OrderBy(item => item.Key, StringComparer.Ordinal))
            output.WriteLine($"{rule}: {files.Values.Sum()} em {files.Count} arquivos");
    }
}
