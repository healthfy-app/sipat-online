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
        ScoreboardFile.Load().Enforce("file-lines", CodeHygieneRules.FileLines(), CodeHygieneRules.MaxLines);

    [Fact]
    public void New_files_hold_one_type_and_mixed_files_gain_none() =>
        ScoreboardFile.Load().Enforce("file-types", CodeHygieneRules.FileTypes(), limit: 1);

    [Fact]
    public void Timespans_outside_options_do_not_grow() =>
        ScoreboardFile.Load().Enforce("timespans", CodeHygieneRules.Timespans(), limit: 0);

    [Fact]
    public void Urls_outside_options_do_not_grow() =>
        ScoreboardFile.Load().Enforce("urls", CodeHygieneRules.Urls(), limit: 0);

    [Fact]
    public void Plan_names_in_csharp_do_not_grow() =>
        ScoreboardFile.Load().Enforce("plan-names", CodeHygieneRules.PlanNamesInCSharp(), limit: 0);

    [Fact]
    public void Plan_names_in_the_screens_come_from_the_plans() =>
        ScoreboardFile.Load().Enforce("plan-names-ts", CodeHygieneRules.PlanNamesInTypeScript(), limit: 0);

    [Fact]
    public void Company_filters_written_by_hand_do_not_grow() =>
        ScoreboardFile.Load().Enforce("tenant-filters", CodeHygieneRules.TenantFilters(), limit: 0);

    [Fact]
    public void Colours_have_a_name_in_the_theme_or_a_file_of_colours() =>
        ScoreboardFile.Load().Enforce("colors", CodeHygieneRules.Colors(), limit: 0);

    [Fact]
    public void Prints_what_is_still_hardcoded()
    {
        var report = CodeHygieneRules.ReportOnly();

        Assert.Equal(new[] { "messages" }, report.Keys.Order(StringComparer.Ordinal));
        foreach (var (rule, files) in report.OrderBy(item => item.Key, StringComparer.Ordinal))
            output.WriteLine($"{rule}: {files.Values.Sum()} em {files.Count} arquivos");
    }
}
