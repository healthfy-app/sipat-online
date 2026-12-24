using System.Text.RegularExpressions;
using SipatOnline.ArchitectureTests.Scoreboard;

namespace SipatOnline.ArchitectureTests;

/// <summary>
/// The modules share one database context, so nothing but this keeps one from changing what another owns: each writes only its
/// own tables, and reads a row of another without tracking it (one that is tracked is saved with whatever was changed in it).
/// </summary>
public sealed partial class ModuleWriteTests
{
    private const string Entities = "src/Infrastructure/SipatOnline.Infrastructure/Persistence/";

    /// <summary>The database context, by the names it goes by, up to the set asked of it.</summary>
    private const string Context = @"(?:\bdb|\bdbContext|<PlatformDbContext>\(\))\s*\.";

    /// <summary>File → the tables of other modules it writes. A new line is a decision of its own, at the reviewer's sight.</summary>
    private static readonly IReadOnlyDictionary<string, string[]> Listed = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        // ADR 0001, "Ajuste guardado na linha da empresa": each column is of the module that uses it, and only that module writes it
        ["Engagement/Chat/EfChatSwitches.cs"] = ["CompanyUnits", "Tenants"],
        ["Engagement/Comments/EfCommentDirectory.cs"] = ["Tenants"],
        ["Learning/Certificates/EfCertificateLogoStore.cs"] = ["Tenants"],
        ["Learning/Certificates/EfCertificateTemplateStore.cs"] = ["Tenants"],
        ["Learning/CompanyVideos/EfCompanyVideoAccounts.cs"] = ["Tenants"],
        ["Learning/Ranking/EfRankingSettingsStore.cs"] = ["Tenants"],
        // ADR 0002: a training is born with who it is for, in the same transaction as its record; from then on that is of Learning
        ["Sipats/Persistence/EfSipatEventStore.cs"] = ["SipatEventTargets"],
    };

    [Fact]
    public void Each_module_writes_only_its_own_tables()
    {
        var owners = Owners();
        var found = RepositoryFiles.Source(".cs")
            .Select(path => (Path: path, Module: InfrastructureOf().Match(path)))
            .Where(file => file.Module.Success)
            .Select(file => (
                Name: $"{file.Module.Groups["module"].Value}/{file.Module.Groups["rest"].Value}",
                Tables: Written(RepositoryFiles.Read(file.Path), owners)
                    .Where(table => owners[table] != file.Module.Groups["module"].Value).Distinct().Order(StringComparer.Ordinal).ToArray()))
            .Where(file => file.Tables.Length > 0)
            .ToDictionary(file => file.Name, file => file.Tables, StringComparer.Ordinal);

        Assert.Equal(Told(Listed), Told(found));
    }

    private static IEnumerable<string> Told(IReadOnlyDictionary<string, string[]> writes) =>
        writes.OrderBy(file => file.Key, StringComparer.Ordinal).Select(file => $"{file.Key}: {string.Join(", ", file.Value)}");

    /// <summary>The module of each set of the context and of each table: the folder its entity is kept in.</summary>
    private static Dictionary<string, string> Owners()
    {
        var files = RepositoryFiles.Source(".cs").Where(path => path.StartsWith(Entities, StringComparison.Ordinal))
            .Select(path => (Module: path[Entities.Length..].Split('/')[0], Text: RepositoryFiles.Read(path))).ToList();
        var entities = files.SelectMany(file => Entity().Matches(file.Text).Select(match => (Name: match.Groups[1].Value, file.Module)))
            .ToDictionary(entity => entity.Name, entity => entity.Module, StringComparer.Ordinal);
        var owners = files.SelectMany(file => Table().Matches(file.Text).Select(match => (Name: match.Groups[1].Value, file.Module)))
            // a set of something that is not ours (the keys ASP.NET signs the cookies with) is of no module
            .Concat(files.SelectMany(file => Set().Matches(file.Text).Where(match => entities.ContainsKey(match.Groups[1].Value))
                .Select(match => (Name: match.Groups[2].Value, Module: entities[match.Groups[1].Value]))))
            .DistinctBy(owner => owner.Name).ToDictionary(owner => owner.Name, owner => owner.Module, StringComparer.Ordinal);
        Assert.True(owners.Count >= 80, $"Só {owners.Count} tabelas achadas.");
        return owners;
    }

    private static IEnumerable<string> Written(string text, Dictionary<string, string> owners)
    {
        var code = Inlined(string.Join('\n', text.Split('\n').Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal))));
        return Change().Matches(code).Concat(Statement().Matches(code)).Concat(Bulk().Matches(code)).Concat(Loaded().Matches(code).Where(IsTracked))
            .Select(match => match.Groups["set"].Value).Where(owners.ContainsKey);
    }

    /// <summary>A query kept in a variable or in a method of the file is written out where it is used, so what is done to it shows whose rows they are.</summary>
    private static string Inlined(string code) => LocalQuery().Matches(code).Aggregate(code, (seen, query) =>
        Regex.Replace(seen, $@"(?<![\w.]){query.Groups["name"].Value}(\([^()]*\))?(?=\s*\.)", $"db.{query.Groups["set"].Value}"));

    private static bool IsTracked(Match load) => !ReadOnly().IsMatch(load.Value);

    [GeneratedRegex(@"^src/Modules/(?<module>\w+)/Infrastructure/[^/]+/(?<rest>.+)$")]
    private static partial Regex InfrastructureOf();

    [GeneratedRegex(@"\bclass (\w+Entity)\b")]
    private static partial Regex Entity();

    [GeneratedRegex(@"\bToTable\(""(\w+)""")]
    private static partial Regex Table();

    [GeneratedRegex(@"\bDbSet<(\w+)> (\w+)")]
    private static partial Regex Set();

    [GeneratedRegex(@"\b(?:var|IQueryable<\w+>)\s+(?<name>\w+)(?:\([^()]*\))?\s*=>?\s*" + Context + @"(?<set>\w+)")]
    private static partial Regex LocalQuery();

    /// <summary><c>db.X.Add(…)</c> and the like.</summary>
    [GeneratedRegex(@"\.(?<set>[A-Z]\w+)\s*\.(?:Add|AddAsync|AddRange|AddRangeAsync|Attach|AttachRange|Update|UpdateRange|Remove|RemoveRange)\(")]
    private static partial Regex Change();

    /// <summary>A command written by hand.</summary>
    [GeneratedRegex(@"\b(?:INSERT INTO|UPDATE|DELETE FROM)\s+\w+\.""(?<set>\w+)""")]
    private static partial Regex Statement();

    /// <summary><c>db.X….ExecuteUpdateAsync(…)</c>: the rows are of the first set of the chain.</summary>
    [GeneratedRegex(Context + @"(?<set>\w+)\b[^;]*?\.Execute(?:Update|Delete)Async\(")]
    private static partial Regex Bulk();

    /// <summary>The rows themselves brought to memory.</summary>
    [GeneratedRegex(Context + @"(?<set>\w+)\b[^;]*?\.(?:Single|SingleOrDefault|First|FirstOrDefault|Find|ToList|ToArray|ToDictionary)Async\(")]
    private static partial Regex Loaded();

    [GeneratedRegex(@"AsNoTracking\(|\.Select(?:Many)?\(|\bselect\b")]
    private static partial Regex ReadOnly();
}
