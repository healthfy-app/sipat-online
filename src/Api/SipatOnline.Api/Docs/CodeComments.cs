using System.Collections.Concurrent;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace SipatOnline.Api.Docs;

/// <summary>What the code says of its own types: the comments the build leaves in a file beside each assembly.</summary>
internal sealed partial class CodeComments
{
    private readonly ConcurrentDictionary<Assembly, IReadOnlyDictionary<string, string>> read = new();

    /// <summary>The summary written on the type; none when it has no comment, or the build left no file.</summary>
    public string? Of(Type type) => read.GetOrAdd(type.Assembly, Read).GetValueOrDefault($"T:{type.FullName}");

    private static IReadOnlyDictionary<string, string> Read(Assembly assembly)
    {
        var file = Path.ChangeExtension(assembly.Location, ".xml");
        if (!File.Exists(file)) return new Dictionary<string, string>();
        return XDocument.Load(file).Descendants("member")
            .Where(member => member.Attribute("name")?.Value.StartsWith("T:", StringComparison.Ordinal) is true && member.Element("summary") is not null)
            .ToDictionary(member => member.Attribute("name")!.Value, member => Said(member.Element("summary")!));
    }

    /// <summary>One line of text: what a comment points at is said by its short name.</summary>
    private static string Said(XElement comment) => Spaces().Replace(string.Concat(comment.Nodes().Select(Said)), " ").Trim();

    private static string Said(XNode part) => part switch
    {
        XText text => text.Value,
        XElement { Name.LocalName: "c" or "code" } code => $"`{code.Value}`",
        XElement element when Pointed(element) is { } name => $"`{name}`",
        XElement element => string.Concat(element.Nodes().Select(Said)),
        _ => string.Empty
    };

    private static string? Pointed(XElement element) =>
        (element.Attribute("cref") ?? element.Attribute("langword") ?? element.Attribute("name"))?.Value.Split('(')[0].Split('.', ':')[^1];

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
