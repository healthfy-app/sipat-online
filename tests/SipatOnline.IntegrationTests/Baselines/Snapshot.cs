using System.Text;

namespace SipatOnline.IntegrationTests.Baselines;

/// <summary>
/// Compares lines with a baseline file kept in the repository. On a difference it writes the new lines next to the
/// baseline as .received.txt, so accepting an intended change is copying one file over the other.
/// </summary>
internal static class Snapshot
{
    private const int ShownLines = 30;

    /// <summary>The folder that holds SipatOnline.slnx.</summary>
    public static string RepositoryRoot { get; } = FindRoot();

    /// <param name="baselinePath">Relative to the repository root, with forward slashes.</param>
    public static void Match(string baselinePath, IReadOnlyList<string> lines)
    {
        var path = Path.Combine(RepositoryRoot, baselinePath);
        var received = Path.ChangeExtension(path, ".received.txt");
        var expected = File.Exists(path)
            ? File.ReadAllText(path).Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n', StringSplitOptions.RemoveEmptyEntries)
            : [];

        if (expected.SequenceEqual(lines, StringComparer.Ordinal))
        {
            File.Delete(received);
            return;
        }

        File.WriteAllText(received, string.Concat(lines.Select(line => line + "\n")), new UTF8Encoding(false));
        Assert.Fail(Message(baselinePath, expected, lines));
    }

    private static string Message(string baselinePath, IReadOnlyList<string> expected, IReadOnlyList<string> actual)
    {
        var added = actual.Except(expected, StringComparer.Ordinal).Select(line => "+ " + line);
        var removed = expected.Except(actual, StringComparer.Ordinal).Select(line => "- " + line);
        var text = new StringBuilder()
            .AppendLine(expected.Count == 0 ? $"Não há base em {baselinePath}." : $"{baselinePath} mudou.")
            .AppendLine("Confira o .received.txt gravado ao lado; se a mudança for de propósito, copie-o sobre o .txt no mesmo PR e explique no PR.");
        foreach (var line in removed.Concat(added).Take(ShownLines))
            text.AppendLine(line);
        return text.ToString();
    }

    private static string FindRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "SipatOnline.slnx"))) return directory.FullName;
        }

        throw new InvalidOperationException($"SipatOnline.slnx não foi achado acima de {AppContext.BaseDirectory}.");
    }
}
