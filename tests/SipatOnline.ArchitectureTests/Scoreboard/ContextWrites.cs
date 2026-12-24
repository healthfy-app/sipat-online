using System.Text.RegularExpressions;

namespace SipatOnline.ArchitectureTests.Scoreboard;

/// <summary>What a file writes through the database context, read from its text.</summary>
internal static partial class ContextWrites
{
    /// <summary>The sets and tables whose rows it adds, changes or takes out, or brings to memory where a change to them would be saved.</summary>
    public static IEnumerable<string> Tables(string text)
    {
        var code = Inlined(Named(Uncommented(text)));
        var tracked = Loaded().Matches(code).Concat(Walked().Matches(code)).Where(load => !ReadOnly().IsMatch(load.Value));
        return Change().Matches(code).Concat(Statement().Matches(code)).Concat(Bulk().Matches(code)).Select(match => match.Groups["set"].Value)
            .Concat(tracked.SelectMany(load => Source().Matches(load.Value).Select(match => match.Groups["set"].Value).Prepend(load.Groups["set"].Value)));
    }

    /// <summary>Whether it gives a row to the context itself, or turns one into something to save: the text does not say of what table.</summary>
    public static bool HandsToTheContext(string text) => Handed().IsMatch(Named(Uncommented(text)));

    private static string Uncommented(string text) =>
        string.Join('\n', text.Split('\n').Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal)));

    /// <summary>The context is called <c>db</c>, whatever the file calls it.</summary>
    private static string Named(string code) => ContextName().Matches(code)
        .Select(match => match.Groups["name"].Value).Where(name => name.Length > 0 && name != "db").Distinct()
        .Aggregate(Resolved().Replace(code, "db"), (seen, name) => Regex.Replace(seen, $@"(?<![\w.]){name}(?=\s*\.)", "db"));

    /// <summary>
    /// A query kept in a variable is written out where its block uses it, and one a method answers, wherever the file asks for it:
    /// what is done to it then shows whose rows they are.
    /// </summary>
    private static string Inlined(string code)
    {
        var queries = LocalQuery().Matches(code);
        foreach (var query in queries.Where(query => !query.Groups["method"].Success).Reverse())
        {
            var end = EndOfBlock(code, query.Index);
            code = code[..query.Index] + WrittenOut(code[query.Index..end], query) + code[end..];
        }

        return queries.Where(query => query.Groups["method"].Success).Aggregate(code, WrittenOut);
    }

    private static string WrittenOut(string code, Match query) =>
        Regex.Replace(code, $@"(?<![\w.]){query.Groups["name"].Value}(\([^()]*\))?(?=\s*\.)", $"db.{query.Groups["set"].Value}");

    private static int EndOfBlock(string code, int start)
    {
        var open = 0;
        for (var at = start; at < code.Length; at++)
        {
            if (code[at] == '{') open++;
            else if (code[at] == '}' && --open < 0) return at;
        }

        return code.Length;
    }

    [GeneratedRegex(@"\bPlatformDbContext\??\s+(?<name>\w+)|\b(?<name>\w+)\s*=\s*[\w.]+<PlatformDbContext>\(\)\s*;")]
    private static partial Regex ContextName();

    /// <summary>The context asked of the container and used at once.</summary>
    [GeneratedRegex(@"\b[\w.]+<PlatformDbContext>\(\)(?=\s*\.)")]
    private static partial Regex Resolved();

    [GeneratedRegex(@"\b(?:var|IQueryable<\w+>)\s+(?<name>\w+)(?<method>\([^()]*\))?\s*=>?\s*db\s*\.(?<set>\w+)")]
    private static partial Regex LocalQuery();

    /// <summary><c>db.X.Add(…)</c> and the like.</summary>
    [GeneratedRegex(@"\.(?<set>[A-Z]\w+)\s*\.(?:Add|AddAsync|AddRange|AddRangeAsync|Attach|AttachRange|Update|UpdateRange|Remove|RemoveRange)\(")]
    private static partial Regex Change();

    /// <summary>A command written by hand.</summary>
    [GeneratedRegex(@"\b(?:INSERT\s+INTO|UPDATE|DELETE\s+FROM|MERGE\s+INTO|TRUNCATE(?:\s+TABLE)?)\s+(?:\\?"")?\w+(?:\\?"")?\.\\?""(?<set>\w+)\\?""", RegexOptions.IgnoreCase)]
    private static partial Regex Statement();

    /// <summary><c>db.X….ExecuteUpdateAsync(…)</c>: the rows are of the first set of the chain.</summary>
    [GeneratedRegex(@"\bdb\s*\.(?<set>\w+)\b[^;]*?\.Execute(?:Update|Delete)(?:Async)?\(")]
    private static partial Regex Bulk();

    /// <summary>The rows themselves brought to memory.</summary>
    [GeneratedRegex(@"\bdb\s*\.(?<set>\w+)\b[^;]*?\.(?:Single|SingleOrDefault|First|FirstOrDefault|Last|LastOrDefault|Find|ToList|ToArray|ToHashSet|ToDictionary|ToLookup|Load|AsEnumerable|AsAsyncEnumerable)(?:Async)?\(")]
    private static partial Regex Loaded();

    /// <summary>The rows themselves, one at a time.</summary>
    [GeneratedRegex(@"\bforeach\s*\([^;{]*?\sin\s+db\s*\.(?<set>\w+)\b[^;{]*")]
    private static partial Regex Walked();

    /// <summary>Another set the same query takes rows from.</summary>
    [GeneratedRegex(@"(?:\bin\s+|\.(?:Join|Concat|Union)\()db\s*\.(?<set>\w+)")]
    private static partial Regex Source();

    /// <summary>What was asked is not the row, but something made of it; or the context was told not to keep it.</summary>
    [GeneratedRegex(@"AsNoTracking\(|\.Select(?:Many)?\(|\bselect\b(?!\s+\w+\s*\))")]
    private static partial Regex ReadOnly();

    [GeneratedRegex(@"\bdb\s*\.(?:(?:Add|AddAsync|AddRange|AddRangeAsync|Attach|AttachRange|Update|UpdateRange|Remove|RemoveRange)\(|Set<|Entry\([^()]*\)\s*\.(?:State\s*=\s*EntityState\.(?:Added|Modified|Deleted)|CurrentValues|Property\([^()]*\)\s*\.CurrentValue\s*=))")]
    private static partial Regex Handed();
}
