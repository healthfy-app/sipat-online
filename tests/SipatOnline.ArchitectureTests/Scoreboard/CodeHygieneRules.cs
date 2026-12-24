using System.Text.RegularExpressions;

namespace SipatOnline.ArchitectureTests.Scoreboard;

/// <summary>
/// The text rules of the scoreboard. Production code is C# outside Migrations and TypeScript outside tests, type
/// declarations, translations and release notes.
/// </summary>
internal static class CodeHygieneRules
{
    public const int MaxLines = 300;

    // Every C# file uses a file-scoped namespace, so a top-level type starts at column 0 and a nested one does not.
    private static readonly Regex TopLevelType = new(
        @"^(?:public |internal |file )?(?:(?:sealed|static|abstract|partial|readonly|unsafe) )*(?:class|record struct|record class|record|interface|enum|struct) [A-Za-z_]\w*",
        RegexOptions.Multiline);

    private static readonly Regex TimeSpanLiteral = new(@"TimeSpan\.From(?:Milliseconds|Seconds|Minutes|Hours|Days)\(\s*[0-9][0-9_.]*\s*\)");
    // The namespaces of XML (a spreadsheet's, an SVG's) are names written as addresses: nobody opens them.
    private static readonly Regex Url = new(@"[""'`]https?://(?!schemas\.openxmlformats\.org/|www\.w3\.org/)");
    private static readonly Regex AddressFile = new(@"(?:Address(?:es)?\.cs|/addresses\.ts)$");
    private static readonly Regex DevelopmentOnly = new(@"/vite[\w.-]*\.config\.ts$|/developmentEntry\.ts$|/playground/");
    private static readonly Regex PlanFile = new(@"/(?:plans|planCatalog|offers)\.ts$");
    private static readonly Regex PlanName = new(@"[""'`](?:Bronze|Prata|Ouro|Diamante)[""'`]", RegexOptions.IgnoreCase);
    private static readonly Regex Color = new(@"#[0-9a-fA-F]{3,8}\b");
    private static readonly Regex ColorFile = new(@"/(?:colors|branding|\w+Colors)\.ts$");
    private static readonly Regex AccentedMessage = new(@"""[^""\n]*[áéíóúâêôãõçÁÉÍÓÚÂÊÔÃÕÇ][^""\n]*""");
    private static readonly Regex TenantFilter = new(@"Where\([^)\n]*\b(?:TenantId|CompanyId)\b");

    /// <summary>Production files above 300 lines.</summary>
    public static IReadOnlyDictionary<string, int> FileLines() =>
        Count(CSharp().Concat(TypeScript()), text => RepositoryFiles.CountLines(text), above: MaxLines);

    /// <summary>C# files with more than one top-level type.</summary>
    public static IReadOnlyDictionary<string, int> FileTypes() =>
        Count(CSharp(), text => TopLevelType.Count(text), above: 1);

    /// <summary>Fixed durations outside the Options classes.</summary>
    public static IReadOnlyDictionary<string, int> Timespans() =>
        Count(CSharpOutsideOptions(), text => TimeSpanLiteral.Count(text), above: 0);

    /// <summary>
    /// Addresses written in the code. They have their places: the Options classes and the *Addresses.cs files in C#, and one
    /// addresses.ts for each app in TypeScript. What only a developer's machine runs is left out.
    /// </summary>
    public static IReadOnlyDictionary<string, int> Urls() =>
        Count(CSharpOutsideOptions().Concat(TypeScript()).Where(path => !AddressFile.IsMatch(path) && !DevelopmentOnly.IsMatch(path)),
            text => Url.Count(text), above: 0);

    /// <summary>Plan names written by hand in C#; they have one place now, the plan catalog.</summary>
    public static IReadOnlyDictionary<string, int> PlanNamesInCSharp() =>
        Count(CSharp(), text => PlanName.Count(text), above: 0);

    /// <summary>
    /// Plan names written by hand in TypeScript. They have their place: the type the API answers with and the portal's catalog
    /// and offers, and the site's plans. A screen says what it locks, and the plan comes from there.
    /// </summary>
    public static IReadOnlyDictionary<string, int> PlanNamesInTypeScript() =>
        Count(TypeScript().Where(path => !PlanFile.IsMatch(path)), text => PlanName.Count(text), above: 0);

    /// <summary>Company filters written by hand in a Where; the global company filter covers them now (phase 2).</summary>
    public static IReadOnlyDictionary<string, int> TenantFilters() =>
        Count(CSharp(), text => TenantFilter.Count(text), above: 0);

    /// <summary>
    /// Colours written in the code. A screen asks the theme for them (ui/palette.css); what is drawn away from the page (a
    /// canvas, a printed document, a chart in a spreadsheet) has them in a file of colours.
    /// </summary>
    public static IReadOnlyDictionary<string, int> Colors() =>
        Count(TypeScript().Where(path => !ColorFile.IsMatch(path)), text => Color.Count(text), above: 0);

    /// <summary>Rule → file → occurrences, only files with at least one.</summary>
    public static IReadOnlyDictionary<string, IReadOnlyDictionary<string, int>> ReportOnly()
    {
        var csharp = CSharp().ToList();
        return new Dictionary<string, IReadOnlyDictionary<string, int>>
        {
            ["messages"] = Count(csharp.Where(path => !Path.GetFileName(path).StartsWith("Development", StringComparison.Ordinal)), text => AccentedMessage.Count(text), above: 0),
        };
    }

    private static IEnumerable<string> CSharp() =>
        RepositoryFiles.Source(".cs").Where(path => !path.Contains("/Migrations/", StringComparison.Ordinal));

    private static IEnumerable<string> CSharpOutsideOptions() =>
        CSharp().Where(path => !path.EndsWith("Options.cs", StringComparison.Ordinal));

    private static IEnumerable<string> TypeScript() =>
        RepositoryFiles.Source(".ts", ".tsx").Where(path =>
            !Path.GetFileName(path).Contains(".test.", StringComparison.Ordinal)
            && !path.Contains("/src/test/", StringComparison.Ordinal)
            && !path.EndsWith(".d.ts", StringComparison.Ordinal)
            && !path.Contains("/i18n/", StringComparison.Ordinal)
            && !path.Contains("/patchNotes/", StringComparison.Ordinal));

    private static Dictionary<string, int> Count(IEnumerable<string> paths, Func<string, int> measure, int above) =>
        paths.Select(path => (Path: path, Value: measure(RepositoryFiles.Read(path))))
            .Where(item => item.Value > above)
            .ToDictionary(item => item.Path, item => item.Value);
}
