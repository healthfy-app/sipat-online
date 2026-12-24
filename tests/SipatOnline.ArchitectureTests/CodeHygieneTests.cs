using SipatOnline.ArchitectureTests.Scoreboard;

namespace SipatOnline.ArchitectureTests;

/// <summary>
/// No new giant files: a new file stays within 300 lines and holds one type, and the big files of today may only
/// shrink. What has a place of its own (a duration, an address, a plan, a colour, a text) is written only there.
/// </summary>
public sealed class CodeHygieneTests
{
    [Fact]
    public void New_files_stay_within_300_lines_and_big_files_do_not_grow() =>
        ScoreboardFile.Load().Enforce("file-lines", CodeHygieneRules.FileLines(), CodeHygieneRules.MaxLines);

    [Fact]
    public void New_files_hold_one_type_and_mixed_files_gain_none() =>
        ScoreboardFile.Load().Enforce("file-types", CodeHygieneRules.FileTypes(), limit: 1);

    [Fact]
    public void A_folder_holds_one_subject_that_can_be_taken_in() =>
        ScoreboardFile.Load().Enforce("folder-files", CodeHygieneRules.FolderFiles(), CodeHygieneRules.MaxFilesInAFolder);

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
    public void Texts_for_people_stay_in_the_files_made_for_them() =>
        ScoreboardFile.Load().Enforce("texts", CodeHygieneRules.Texts(), limit: 0);

    [Fact]
    public void Colours_have_a_name_in_the_theme_or_a_file_of_colours() =>
        ScoreboardFile.Load().Enforce("colors", CodeHygieneRules.Colors(), limit: 0);

    [Fact]
    public void The_look_of_a_screen_is_made_of_the_classes_of_the_theme() =>
        ScoreboardFile.Load().Enforce("styled-classes", CodeHygieneRules.StyledClasses(), limit: 0);

    [Fact]
    public void A_file_exports_only_what_another_one_asks_for() =>
        ScoreboardFile.Load().Enforce("exports", CodeHygieneRules.UnaskedExports(), limit: 0);
}
