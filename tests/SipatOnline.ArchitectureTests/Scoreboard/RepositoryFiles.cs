namespace SipatOnline.ArchitectureTests.Scoreboard;

/// <summary>
/// The repository's source files as the ratchets see them: paths relative to the root with '/', generated folders left
/// out and text with LF, so Windows and the Linux CI count the same.
/// </summary>
internal static class RepositoryFiles
{
    private static readonly string[] GeneratedFolders = ["bin", "obj", "node_modules", "dist", "TestResults", ".git"];

    /// <summary>The folder that holds SipatOnline.slnx.</summary>
    public static string Root { get; } = FindRoot();

    /// <summary>Files under src/ with one of the extensions, in ordinal order.</summary>
    public static IReadOnlyList<string> Source(params string[] extensions) => Under("src", extensions);

    /// <summary>The same, under tests/.</summary>
    public static IReadOnlyList<string> Tests(params string[] extensions) => Under("tests", extensions);

    public static bool IsGenerated(string relativePath) =>
        relativePath.Split('/').Any(segment => GeneratedFolders.Contains(segment, StringComparer.OrdinalIgnoreCase));

    public static string Read(string relativePath) =>
        File.ReadAllText(Path.Combine(Root, relativePath)).Replace("\r\n", "\n", StringComparison.Ordinal);

    public static int CountLines(string text)
    {
        var normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal);
        if (normalized.Length == 0) return 0;
        var breaks = normalized.Count(character => character == '\n');
        return normalized[^1] == '\n' ? breaks : breaks + 1;
    }

    private static List<string> Under(string folder, string[] extensions) =>
        Walk(Path.Combine(Root, folder))
            .Where(path => extensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase))
            .Select(path => Path.GetRelativePath(Root, path).Replace('\\', '/'))
            .Order(StringComparer.Ordinal)
            .ToList();

    private static IEnumerable<string> Walk(string directory)
    {
        foreach (var file in Directory.EnumerateFiles(directory))
            yield return file;

        foreach (var child in Directory.EnumerateDirectories(directory))
        {
            if (GeneratedFolders.Contains(Path.GetFileName(child), StringComparer.OrdinalIgnoreCase)) continue;
            foreach (var file in Walk(child))
                yield return file;
        }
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
