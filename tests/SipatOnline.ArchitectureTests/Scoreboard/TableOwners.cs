using System.Text.RegularExpressions;

namespace SipatOnline.ArchitectureTests.Scoreboard;

/// <summary>The module of each table: the folder its entity is kept in.</summary>
internal static partial class TableOwners
{
    private const string Folder = "src/Infrastructure/SipatOnline.Infrastructure/Persistence/";

    /// <summary>By the name of its set in the context and by its own in the database.</summary>
    public static IReadOnlyDictionary<string, string> Read()
    {
        var (files, entities) = (Files(), Entities());
        var owners = files.SelectMany(file => Table().Matches(file.Text).Select(match => (Name: match.Groups[1].Value, file.Module)))
            // a set of something that is not ours (the keys ASP.NET signs the cookies with) is of no module
            .Concat(files.SelectMany(file => Set().Matches(file.Text).Where(match => entities.ContainsKey(match.Groups[1].Value))
                .Select(match => (Name: match.Groups[2].Value, Module: entities[match.Groups[1].Value]))))
            .DistinctBy(owner => owner.Name).ToDictionary(owner => owner.Name, owner => owner.Module, StringComparer.Ordinal);
        Assert.True(owners.Count >= 80, $"Só {owners.Count} tabelas achadas.");
        return owners;
    }

    public static IReadOnlyDictionary<string, string> Entities() =>
        Files().SelectMany(file => Entity().Matches(file.Text).Select(match => (Name: match.Groups[1].Value, file.Module)))
            .ToDictionary(entity => entity.Name, entity => entity.Module, StringComparer.Ordinal);

    public static IReadOnlyList<(string Module, string Text)> Files() =>
        [.. RepositoryFiles.Source(".cs").Where(path => path.StartsWith(Folder, StringComparison.Ordinal)).Select(path => (path[Folder.Length..].Split('/')[0], RepositoryFiles.Read(path)))];

    [GeneratedRegex(@"\bclass (\w+Entity)\b")]
    private static partial Regex Entity();

    [GeneratedRegex(@"\bToTable\(""(\w+)""")]
    private static partial Regex Table();

    [GeneratedRegex(@"\bDbSet<(\w+)> (\w+)")]
    private static partial Regex Set();
}
