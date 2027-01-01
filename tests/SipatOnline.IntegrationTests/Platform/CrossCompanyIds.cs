using System.Text.RegularExpressions;

namespace SipatOnline.IntegrationTests.Platform;

/// <summary>
/// Company B's ids, each by what it is of, and how they fill a route: a parameter takes the id its name asks for, {id:guid}
/// takes each of them, a number 1 and text "sonda". A guid whose name is not known here fails the probe
/// (<see cref="CrossCompanyProbe.Unknown"/>): one that no company has would be answered 404 to everyone, and prove nothing.
/// </summary>
internal sealed class CrossCompanyIds(IReadOnlyDictionary<string, Guid> ids)
{
    public const string Company = "company", Unit = "unit", Sector = "sector", Person = "person", Training = "training", Course = "course", Day = "day",
        Track = "track", Lesson = "lesson", Video = "video", Draw = "draw", Certificate = "certificate", Template = "template";

    private const string OtherGuid = "00000000-0000-0000-0000-0000000000b0";

    /// <summary>The guids that take no id of B, each with why.</summary>
    public static IReadOnlyDictionary<string, string> LeftOut { get; } = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["gameId"] = "a game may be the operation's, the same in every company: who played it is only ever looked for among the people of whoever asks",
        ["imageId"] = "the picture of a game has no company: any signed-in person opens it by its address, on purpose",
        ["linkId"] = "it only narrows the list of who waits to be let in, which is asked here with B's unit",
    };

    private static readonly Regex Parameter = new(@"\{\*{0,2}(?<name>[A-Za-z_]\w*)(?<rest>[^}]*)\}");

    private static readonly Dictionary<string, string> ByName = new(StringComparer.Ordinal)
    {
        ["unitId"] = Unit,
        ["sectorId"] = Sector,
        ["userId"] = Person,
        ["participantId"] = Person,
        ["sipatId"] = Training,
        ["sipatEventId"] = Training,
        ["training"] = Training,
        ["trainingId"] = Training,
        ["courseId"] = Course,
        ["dayId"] = Day,
        ["trackId"] = Track,
        ["lessonId"] = Lesson,
        ["videoId"] = Video,
        ["drawId"] = Draw,
        ["certificateId"] = Certificate,
        ["templateId"] = Template,
        ["companyId"] = Company,
        ["tenantId"] = Company,
    };

    public Guid this[string what] => ids[what];

    /// <summary>Whether a parameter with this name takes one of B's ids.</summary>
    public static bool Knows(string name) => ByName.ContainsKey(name);

    /// <summary>What B has that none of these paths carries.</summary>
    public IEnumerable<string> NotIn(IReadOnlyCollection<string> paths) =>
        ids.Where(item => !paths.Any(path => path.Contains(Text(item.Value), StringComparison.OrdinalIgnoreCase))).Select(item => item.Key);

    /// <summary>Whether the path carries any of B's ids.</summary>
    public bool Carries(string path) => ids.Values.Any(id => path.Contains(Text(id), StringComparison.OrdinalIgnoreCase));

    /// <summary>The path with each of B's ids written as its name, the same in every run: a line of the baseline.</summary>
    public string Named(string path) =>
        ids.Aggregate(path, (text, item) => text.Replace(Text(item.Value), "{" + item.Key + "}", StringComparison.OrdinalIgnoreCase));

    /// <summary>The path with each of B's ids swapped for one that no company has.</summary>
    public string Absent(string path) =>
        ids.Values.Aggregate(path, (text, id) => text.Replace(Text(id), OtherGuid, StringComparison.OrdinalIgnoreCase));

    /// <summary>One path per combination of values; only {id:guid} has more than one.</summary>
    public IEnumerable<string> Expand(string route)
    {
        IEnumerable<string> paths = [""];
        var position = 0;
        foreach (Match parameter in Parameter.Matches(route))
        {
            var literal = route[position..parameter.Index];
            var values = Values(parameter.Groups["name"].Value, parameter.Groups["rest"].Value);
            paths = paths.SelectMany(path => values.Select(value => path + literal + value)).ToList();
            position = parameter.Index + parameter.Length;
        }

        return paths.Select(path => path + route[position..]);
    }

    private IReadOnlyList<string> Values(string name, string constraint)
    {
        if (ByName.TryGetValue(name, out var what)) return [Text(ids[what])];
        if (constraint.Contains(":guid", StringComparison.Ordinal))
            return name == "id" ? [.. ids.Where(item => item.Key != Company).Select(item => Text(item.Value))] : [OtherGuid];
        if (constraint.Contains(":long", StringComparison.Ordinal) || constraint.Contains(":int", StringComparison.Ordinal)) return ["1"];
        // the place of a picture in the certificate: B sent the cover of its own
        return name == "slot" ? ["cover"] : ["sonda"];
    }

    private static string Text(Guid id) => id.ToString("D");
}
