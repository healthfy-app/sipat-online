using System.Text.RegularExpressions;

namespace SipatOnline.IntegrationTests.Platform;

/// <summary>
/// Company B's ids and how they fill a route: a parameter takes the id its name asks for, {id:guid} takes each of them,
/// any other guid a fixed one no company has, a number 1 and text "sonda".
/// </summary>
internal sealed record CrossCompanyIds(Guid Company, Guid Unit, Guid Sector, Guid Person, Guid Training, Guid Track, Guid Lesson)
{
    private const string OtherGuid = "00000000-0000-0000-0000-0000000000b0";

    private static readonly Regex Parameter = new(@"\{\*{0,2}(?<name>[A-Za-z_]\w*)(?<rest>[^}]*)\}");

    private static readonly Dictionary<string, Func<CrossCompanyIds, Guid>> ByName = new(StringComparer.Ordinal)
    {
        ["unitId"] = ids => ids.Unit,
        ["sectorId"] = ids => ids.Sector,
        ["userId"] = ids => ids.Person,
        ["participantId"] = ids => ids.Person,
        ["sipatId"] = ids => ids.Training,
        ["sipatEventId"] = ids => ids.Training,
        ["training"] = ids => ids.Training,
        ["trainingId"] = ids => ids.Training,
        ["trackId"] = ids => ids.Track,
        ["lessonId"] = ids => ids.Lesson,
        ["companyId"] = ids => ids.Company,
        ["tenantId"] = ids => ids.Company,
    };

    /// <summary>Whether a query parameter with this name takes one of B's ids.</summary>
    public static bool Knows(string name) => ByName.ContainsKey(name);

    /// <summary>Whether the path carries any of B's ids.</summary>
    public bool Carries(string path) => All().Any(item => path.Contains(Text(item.Id), StringComparison.OrdinalIgnoreCase));

    /// <summary>The path with each of B's ids written as its name, the same in every run: a line of the baseline.</summary>
    public string Named(string path) =>
        All().Aggregate(path, (text, item) => text.Replace(Text(item.Id), "{" + item.Name + "}", StringComparison.OrdinalIgnoreCase));

    /// <summary>The path with each of B's ids swapped for one that no company has.</summary>
    public string Absent(string path) =>
        All().Aggregate(path, (text, item) => text.Replace(Text(item.Id), OtherGuid, StringComparison.OrdinalIgnoreCase));

    private (Guid Id, string Name)[] All() =>
        [(Company, "company"), (Unit, "unit"), (Sector, "sector"), (Person, "person"), (Training, "training"), (Track, "track"), (Lesson, "lesson")];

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
        if (ByName.TryGetValue(name, out var id)) return [Text(id(this))];
        if (constraint.Contains(":guid", StringComparison.Ordinal))
            return name == "id" ? [Text(Unit), Text(Sector), Text(Person), Text(Training), Text(Track), Text(Lesson)] : [OtherGuid];
        if (constraint.Contains(":long", StringComparison.Ordinal) || constraint.Contains(":int", StringComparison.Ordinal)) return ["1"];
        return ["sonda"];
    }

    private static string Text(Guid id) => id.ToString("D");
}
