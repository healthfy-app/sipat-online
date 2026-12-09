using System.Globalization;
using System.Text;

namespace SipatOnline.ArchitectureTests.Scoreboard;

/// <summary>
/// Baselines/scoreboard.txt: one line per rule and key with the value allowed today, and the lines follow the code
/// exactly. A key that is not listed may not pass the rule's limit, and a listed value may not go up; a value that
/// went down or a key that left the list fails too until its line follows, or the code could grow back unseen and a
/// file created where a moved one was would inherit its allowance.
/// </summary>
internal sealed class ScoreboardFile
{
    public const string BaselinePath = "tests/SipatOnline.ArchitectureTests/Baselines/scoreboard.txt";

    private readonly Dictionary<(string Rule, string Key), int> entries;

    private ScoreboardFile(Dictionary<(string Rule, string Key), int> entries) => this.entries = entries;

    public static ScoreboardFile Load()
    {
        var path = Path.Combine(RepositoryFiles.Root, BaselinePath);
        return Parse(File.Exists(path) ? File.ReadAllText(path) : "");
    }

    /// <summary>Lines are rule&lt;TAB&gt;key&lt;TAB&gt;value; empty lines and lines starting with # are skipped.</summary>
    public static ScoreboardFile Parse(string text)
    {
        var entries = new Dictionary<(string Rule, string Key), int>();
        foreach (var line in text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n'))
        {
            if (line.Length == 0 || line.StartsWith('#')) continue;

            var parts = line.Split('\t');
            if (parts.Length != 3 || !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var value))
                throw new FormatException($"Linha inválida em {BaselinePath}: \"{line}\". O formato é regra<TAB>chave<TAB>valor.");

            entries[(parts[0], parts[1])] = value;
        }

        return new ScoreboardFile(entries);
    }

    /// <param name="limit">The highest value a key that is not listed may have.</param>
    public (IReadOnlyList<string> Worse, IReadOnlyList<string> Better) Compare(string rule, IReadOnlyDictionary<string, int> current, int limit)
    {
        var listed = entries.Where(entry => entry.Key.Rule == rule).ToDictionary(entry => entry.Key.Key, entry => entry.Value);
        var worse = new List<string>();
        var better = new List<string>();
        foreach (var key in listed.Keys.Union(current.Keys).Order(StringComparer.Ordinal))
        {
            var known = listed.TryGetValue(key, out var allowed);
            var present = current.TryGetValue(key, out var value);
            if (!known && value > limit) worse.Add($"{rule}: {key} é novo, com {value} (o limite é {limit})");
            else if (known && present && value > allowed) worse.Add($"{rule}: {key} subiu de {allowed} para {value}");
            else if (known && present && value < allowed) better.Add($"{rule}: {key} desceu de {allowed} para {value}; baixe a linha");
            else if (known && !present) better.Add($"{rule}: {key} saiu da lista; apague a linha");
        }

        return (worse, better);
    }

    /// <summary>Null when the code and the rule's lines agree; otherwise every difference and the lines to write.</summary>
    public string? Verdict(string rule, IReadOnlyDictionary<string, int> current, int limit)
    {
        var (worse, better) = Compare(rule, current, limit);
        if (worse.Count == 0 && better.Count == 0) return null;

        var listed = entries.Where(entry => entry.Key.Rule == rule).ToDictionary(entry => entry.Key.Key, entry => entry.Value);
        var changed = current
            .Where(entry => !listed.TryGetValue(entry.Key, out var allowed) || allowed != entry.Value)
            .OrderBy(entry => entry.Key, StringComparer.Ordinal)
            .Select(entry => $"{rule}\t{entry.Key}\t{entry.Value}\n");
        var text = new StringBuilder($"O placar de {rule} não bate com {BaselinePath}.\n");
        if (worse.Count > 0)
        {
            text.Append("Piorou: separe o código. Se precisar mesmo crescer, escreva a linha no mesmo PR e diga por quê no PR.\n");
            foreach (var line in worse) text.Append("  ").Append(line).Append('\n');
        }

        if (better.Count > 0)
        {
            text.Append("Melhorou: a linha acompanha no mesmo PR, senão o código volta a crescer sem ninguém ver.\n");
            foreach (var line in better) text.Append("  ").Append(line).Append('\n');
        }

        return text
            .Append("Arquivo ou tipo que mudou de lugar: a linha que saiu e a que entrou são o mesmo código; troque uma pela outra.\n")
            .Append("Linhas que mudam (as que saíram da lista somem do arquivo):\n")
            .AppendJoin("", changed)
            .Append($"A regra inteira, como está hoje, fica em scoreboard.{rule}.received.txt quando o teste roda na sua máquina.")
            .ToString();
    }

    /// <summary>Writes the rule's current lines to Baselines/scoreboard.&lt;rule&gt;.received.txt, ready to paste.</summary>
    public static void WriteReceived(string rule, IReadOnlyDictionary<string, int> current)
    {
        var path = ReceivedPath(rule);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var lines = current.OrderBy(entry => entry.Key, StringComparer.Ordinal).Select(entry => $"{rule}\t{entry.Key}\t{entry.Value}\n");
        File.WriteAllText(path, string.Concat(lines), new UTF8Encoding(false));
    }

    /// <summary>Fails on any difference between the code and the rule's lines, and writes the rule's lines of today.</summary>
    public void Enforce(string rule, IReadOnlyDictionary<string, int> current, int limit)
    {
        var verdict = Verdict(rule, current, limit);
        if (verdict is null)
        {
            File.Delete(ReceivedPath(rule));
            return;
        }

        WriteReceived(rule, current);
        Assert.Fail(verdict);
    }

    // Each rule writes its own file: xUnit runs the test classes in parallel.
    private static string ReceivedPath(string rule) =>
        Path.Combine(RepositoryFiles.Root, "tests", "SipatOnline.ArchitectureTests", "Baselines", $"scoreboard.{rule}.received.txt");
}
