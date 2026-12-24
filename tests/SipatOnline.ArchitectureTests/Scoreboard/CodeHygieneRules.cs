using System.Text.RegularExpressions;

namespace SipatOnline.ArchitectureTests.Scoreboard;

/// <summary>
/// The text rules of the scoreboard. Production code is C# outside Migrations and TypeScript outside tests, type
/// declarations, translations and release notes. A test is held to the size of its file and to one type in it, and to
/// nothing else. What a comment says is not counted.
/// </summary>
internal static class CodeHygieneRules
{
    public const int MaxLines = 300;
    public const int MaxFilesInAFolder = 45;

    // Every C# file uses a file-scoped namespace, so a top-level type starts at column 0 and a nested one does not.
    private static readonly Regex TopLevelType = new(
        @"^(?:public |internal |file )?(?:(?:sealed|static|abstract|partial|readonly|unsafe) )*(?:class|record struct|record class|record|interface|enum|struct) [A-Za-z_]\w*",
        RegexOptions.Multiline);

    private static readonly Regex TimeSpanLiteral = new(@"TimeSpan\.From(?:Milliseconds|Seconds|Minutes|Hours|Days)\(\s*[0-9][0-9_.]*\s*\)");
    // An address has // too, after its colon.
    private static readonly Regex Comment = new(@"/\*.*?\*/|(?<!:)//[^\n]*", RegexOptions.Singleline);
    // The namespaces of XML (a spreadsheet's, an SVG's) are names written as addresses: nobody opens them.
    private static readonly Regex Url = new(@"https?://(?!schemas\.openxmlformats\.org/|www\.w3\.org/)");
    private static readonly Regex AddressFile = new(@"Address(?:es)?\.cs$|^src/Web/(?:SipatOnline\.Web/src|SipatVideoPlayer/src/core)/addresses\.ts$");
    private static readonly Regex DevelopmentOnly = new(@"/vite[\w.-]*\.config\.ts$|/developmentEntry\.ts$|/playground/");
    private static readonly Regex PlanFile = new(@"^src/(?:Site/src/plans|Web/SipatOnline\.Web/src/(?:api/plans|plans/(?:planCatalog|offers)))\.ts$");
    // In a text or on the page. A property (metal.Ouro) or a key ({ Ouro: … }) is not a text: the compiler knows them.
    private static readonly Regex PlanName = new(
        @"[""'`](?i:Bronze|Prata|Ouro|Diamante)[""'`]|(?<![.\w])(?:Bronze|Prata|Ouro|Diamante)\b(?!:\s*[\[{'""`])");
    // The # of a link to a part of the page is not of a colour. One written by its numbers is a colour too, but for the pure
    // black and the pure white of a shadow or a gleam, and for one the code works out (rgb(${red} …).
    private static readonly Regex Color = new(
        @"(?<!\b(?:href|to)=\{?[""'`])#(?:[0-9a-fA-F]{8}|[0-9a-fA-F]{6}|[0-9a-fA-F]{3,4})\b"
        + @"|(?<![a-zA-Z-])(?:rgba?|hsla?|hwb|lab|lch|oklab|oklch)\([\s_]*(?!(?:0[\s,_]+0[\s,_]+0|255[\s,_]+255[\s,_]+255)\b)[\d.]");
    private static readonly Regex ColorFile = new(
        @"^src/Web/SipatOnline\.Web/src/(?:ui/colors|branding)\.ts$|/\w+Colors\.ts$|^src/Web/SipatOnline\.Web/src/ui/palette\.css$|^src/Site/src/site\.css$");
    // The player is a package of its own, that brings its look to whoever uses it.
    private static readonly Regex OwnStyles = new(@"^src/Web/SipatVideoPlayer/");
    private static readonly Regex StyleText = new(@"""[^""\n]*""|'[^'\n]*'");
    private static readonly Regex Selector = new(@"(?<=^|[{};])[^{};@]*(?=\{)");
    private static readonly Regex ClassName = new(@"\.[a-zA-Z_]");
    private static readonly Regex Literal = new(@"""[^""\n]*""");
    private static readonly Regex AccentedText = new(@"""[^""\n]*[áéíóúâêôãõçÁÉÍÓÚÂÊÔÃÕÇ][^""\n]*""");
    // A line of the log and an expression that reads what people wrote are not texts said to anybody.
    private static readonly Regex NotSaid = new(@"\[(?:LoggerMessage|GeneratedRegex)\([\s\S]*?\)\]");
    private static readonly Regex TextFile = new(@"(?:Errors|Words|Names|Letter|Pdf|PdfRenderer|Sheets?|Options|/Portuguese)\.cs$");
    private static readonly Regex Export = new(
        @"^export (?:async )?(?:const|let|function|class|type|interface|enum) (?<name>[A-Za-z_$][\w$]*)", RegexOptions.Multiline);
    private static readonly Regex Word = new(@"[A-Za-z_$][\w$]*");
    private static readonly Regex TenantFilter = new(@"Where\([^)\n]*\b(?:TenantId|CompanyId)\b");

    /// <summary>Files above 300 lines, the tests too.</summary>
    public static IReadOnlyDictionary<string, int> FileLines() =>
        Count(CSharp().Concat(TypeScript()).Concat(Tests()), text => RepositoryFiles.CountLines(text), above: MaxLines);

    /// <summary>
    /// Folders with more files side by side than somebody finds their way in, the tests too: past the limit the subject
    /// has parts, and each part a folder. The migrations stay in one, as the tool that applies them expects.
    /// </summary>
    public static IReadOnlyDictionary<string, int> FolderFiles() =>
        CSharp().Concat(TypeScript()).Concat(Tests()).GroupBy(path => path[..path.LastIndexOf('/')])
            .Where(folder => folder.Count() > MaxFilesInAFolder)
            .ToDictionary(folder => folder.Key, folder => folder.Count());

    /// <summary>C# files with more than one top-level type, the tests too.</summary>
    public static IReadOnlyDictionary<string, int> FileTypes() =>
        Count(CSharp().Concat(CSharpTests()), text => TopLevelType.Count(text), above: 1);

    /// <summary>Fixed durations outside the Options classes.</summary>
    public static IReadOnlyDictionary<string, int> Timespans() =>
        Count(CSharpOutsideOptions(), text => TimeSpanLiteral.Count(text), above: 0);

    /// <summary>
    /// Addresses written in the code. They have their places: the Options classes and the *Addresses.cs files in C#, and one
    /// addresses.ts for each app in TypeScript. What only a developer's machine runs is left out.
    /// </summary>
    public static IReadOnlyDictionary<string, int> Urls() =>
        Count(CSharpOutsideOptions().Concat(TypeScript()).Where(path => !AddressFile.IsMatch(path) && !DevelopmentOnly.IsMatch(path)),
            UrlsIn, above: 0);

    /// <summary>Plan names written by hand in C#; they have one place now, the plan catalog.</summary>
    public static IReadOnlyDictionary<string, int> PlanNamesInCSharp() =>
        Count(CSharp(), PlanTextsIn, above: 0);

    /// <summary>
    /// Plan names written by hand in TypeScript. They have their place: the type the API answers with and the portal's catalog
    /// and offers, and the site's plans. A screen says what it locks, and the plan comes from there.
    /// </summary>
    public static IReadOnlyDictionary<string, int> PlanNamesInTypeScript() =>
        Count(TypeScript().Where(path => !PlanFile.IsMatch(path)), PlanNamesIn, above: 0);

    /// <summary>Company filters written by hand in a Where; the global company filter covers them now (phase 2).</summary>
    public static IReadOnlyDictionary<string, int> TenantFilters() =>
        Count(CSharp(), text => TenantFilter.Count(text), above: 0);

    /// <summary>
    /// Texts for people written in the middle of the code. They have their places: the refusals of a subject in its *Errors.cs,
    /// what is said of it in its *Words.cs or *Names.cs, an e-mail, a document or a sheet in the file that writes it, and what a
    /// setting says when it is wrong in its *Options.cs. The sample content of the development data is left out.
    /// </summary>
    public static IReadOnlyDictionary<string, int> Texts() =>
        Count(CSharp().Where(path => !TextFile.IsMatch(path) && !path.Contains("/SipatOnline.DevelopmentData/", StringComparison.Ordinal)),
            TextsIn, above: 0);

    /// <summary>
    /// Colours written in the code. A screen asks the theme for them (ui/palette.css); what is drawn away from the page (a
    /// canvas, a printed document, a chart in a spreadsheet) has them in a file of colours.
    /// </summary>
    public static IReadOnlyDictionary<string, int> Colors() =>
        Count(TypeScript().Concat(Styles()).Where(path => !ColorFile.IsMatch(path)), ColorsIn, above: 0);

    /// <summary>Classes with their look written in a stylesheet. A screen is made of the classes of the theme (Tailwind).</summary>
    public static IReadOnlyDictionary<string, int> StyledClasses() => Count(Styles(), StyledClassesIn, above: 0);

    /// <summary>
    /// What a TypeScript file exports and no other file names. The compiler tells what a file no longer uses, but takes an
    /// export as used: one that nobody asks for hides dead code from it.
    /// </summary>
    public static IReadOnlyDictionary<string, int> UnaskedExports()
    {
        var files = RepositoryFiles.Source(".ts", ".tsx", ".js", ".mjs", ".html").Where(path => !path.Contains("/public/", StringComparison.Ordinal))
            .ToDictionary(path => path, path => Code(RepositoryFiles.Read(path)));
        return UnaskedIn(files, TypeScript().Where(path => !DevelopmentOnly.IsMatch(path)));
    }

    /// <summary>The same, of <paramref name="offering"/>, among these files: path and code.</summary>
    public static IReadOnlyDictionary<string, int> UnaskedIn(IReadOnlyDictionary<string, string> files, IEnumerable<string> offering)
    {
        var readers = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var name in files.Values.SelectMany(code => Word.Matches(code).Select(word => word.Value).Distinct()))
            readers[name] = readers.GetValueOrDefault(name) + 1;

        return offering.Select(path => (Path: path, Value: Export.Matches(files[path]).Count(export => readers[export.Groups["name"].Value] == 1)))
            .Where(item => item.Value > 0)
            .ToDictionary(item => item.Path, item => item.Value);
    }

    public static int UrlsIn(string text) => Url.Count(Code(text));

    public static int ColorsIn(string text) => Color.Count(Code(text));

    public static int StyledClassesIn(string text) =>
        Selector.Matches(StyleText.Replace(Code(text), "")).Count(selector => ClassName.IsMatch(selector.Value));

    public static int PlanNamesIn(string text) => PlanName.Count(Code(text));

    /// <summary>In C# the names of the plans are also the members of CompanyPlan: only what is inside a text counts.</summary>
    public static int PlanTextsIn(string text) => Literal.Matches(Code(text)).Sum(literal => PlanName.Count(literal.Value));

    public static int TextsIn(string text) => AccentedText.Count(NotSaid.Replace(Code(text), ""));

    private static string Code(string text) => Comment.Replace(text, "");

    private static IEnumerable<string> CSharp() =>
        RepositoryFiles.Source(".cs").Where(path => !path.Contains("/Migrations/", StringComparison.Ordinal));

    private static IEnumerable<string> CSharpOutsideOptions() =>
        CSharp().Where(path => !path.EndsWith("Options.cs", StringComparison.Ordinal));

    private static IEnumerable<string> TypeScript() =>
        RepositoryFiles.Source(".ts", ".tsx").Where(path =>
            !IsTest(path)
            && !path.EndsWith(".d.ts", StringComparison.Ordinal)
            && !path.Contains("/i18n/", StringComparison.Ordinal)
            && !path.Contains("/patchNotes/", StringComparison.Ordinal));

    /// <summary>The tests of the server and of the load, and the ones that live among the screens with what they share.</summary>
    private static IEnumerable<string> Tests() =>
        RepositoryFiles.Tests(".cs", ".js", ".mjs", ".ts").Concat(RepositoryFiles.Source(".ts", ".tsx").Where(IsTest));

    private static IEnumerable<string> CSharpTests() => Tests().Where(path => path.EndsWith(".cs", StringComparison.Ordinal));

    private static bool IsTest(string path) =>
        Path.GetFileName(path).Contains(".test.", StringComparison.Ordinal) || path.Contains("/test/", StringComparison.Ordinal);

    private static IEnumerable<string> Styles() => RepositoryFiles.Source(".css").Where(path => !OwnStyles.IsMatch(path));

    private static Dictionary<string, int> Count(IEnumerable<string> paths, Func<string, int> measure, int above) =>
        paths.Select(path => (Path: path, Value: measure(RepositoryFiles.Read(path))))
            .Where(item => item.Value > above)
            .ToDictionary(item => item.Path, item => item.Value);
}
