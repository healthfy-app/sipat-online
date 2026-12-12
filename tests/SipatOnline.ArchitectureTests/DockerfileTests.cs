using System.Text.RegularExpressions;
using SipatOnline.ArchitectureTests.Scoreboard;

namespace SipatOnline.ArchitectureTests;

/// <summary>
/// The image restores the API from its project files alone, before the code is copied. A project the API needs and the
/// Dockerfile does not copy is not restored, and the publish fails only on the deploy.
/// </summary>
public sealed partial class DockerfileTests
{
    [Fact]
    public void Restores_every_project_the_api_needs()
    {
        var copied = CopiedProject().Matches(RepositoryFiles.Read("Dockerfile")).Select(match => match.Groups[1].Value).ToHashSet();
        var missing = Needed("src/Api/SipatOnline.Api/SipatOnline.Api.csproj").Where(project => !copied.Contains(project)).Order().ToList();
        Assert.True(missing.Count == 0, "O Dockerfile não copia, antes do restore: " + string.Join(", ", missing));
    }

    /// <summary>The project and every project it references, directly or through another one.</summary>
    private static HashSet<string> Needed(string project)
    {
        var found = new HashSet<string>(StringComparer.Ordinal);
        var pending = new Stack<string>([project]);
        while (pending.TryPop(out var current))
        {
            if (!found.Add(current)) continue;
            var folder = Path.GetDirectoryName(Path.Combine(RepositoryFiles.Root, current))!;
            foreach (Match reference in ProjectReference().Matches(RepositoryFiles.Read(current)))
            {
                var path = Path.GetFullPath(Path.Combine(folder, reference.Groups[1].Value.Replace('\\', '/')));
                pending.Push(Path.GetRelativePath(RepositoryFiles.Root, path).Replace('\\', '/'));
            }
        }

        return found;
    }

    [GeneratedRegex(@"^COPY\s+(\S+\.csproj)\s", RegexOptions.Multiline)]
    private static partial Regex CopiedProject();

    [GeneratedRegex(@"<ProjectReference\s+Include=""([^""]+)""")]
    private static partial Regex ProjectReference();
}
