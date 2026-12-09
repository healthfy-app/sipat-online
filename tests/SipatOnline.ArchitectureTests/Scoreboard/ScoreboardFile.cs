using System.Globalization;
using System.Text;
using Xunit.Abstractions;

namespace SipatOnline.ArchitectureTests.Scoreboard;

/// <summary>
/// Baselines/scoreboard.txt: one line per rule and key with the value allowed today. A listed value may go down and
/// never up; a key that is not listed may not pass the rule's limit.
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

    /// <summary>Writes the rule's current lines to Baselines/scoreboard.&lt;rule&gt;.received.txt, ready to paste.</summary>
    public static void WriteReceived(string rule, IReadOnlyDictionary<string, int> current)
    {
        var path = ReceivedPath(rule);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var lines = current.OrderBy(entry => entry.Key, StringComparer.Ordinal).Select(entry => $"{rule}\t{entry.Key}\t{entry.Value}\n");
        File.WriteAllText(path, string.Concat(lines), new UTF8Encoding(false));
    }

    /// <summary>Fails when the rule got worse; when it only got better, says so and writes the lines to lower.</summary>
    public void Enforce(string rule, IReadOnlyDictionary<string, int> current, int limit, ITestOutputHelper output)
    {
        var (worse, better) = Compare(rule, current, limit);
        if (worse.Count == 0 && better.Count == 0)
        {
            File.Delete(ReceivedPath(rule));
            return;
        }

        WriteReceived(rule, current);
        foreach (var line in better)
            output.WriteLine(line);

        if (worse.Count > 0)
        {
            Assert.Fail(string.Join('\n', worse)
                + $"\nSepare o código. Se precisar mesmo crescer, ajuste a linha em {BaselinePath} no mesmo PR e diga por quê no PR."
                + $" As linhas atuais estão em scoreboard.{rule}.received.txt.");
        }
    }

    // Each rule writes its own file: xUnit runs the test classes in parallel.
    private static string ReceivedPath(string rule) =>
        Path.Combine(RepositoryFiles.Root, "tests", "SipatOnline.ArchitectureTests", "Baselines", $"scoreboard.{rule}.received.txt");
}
