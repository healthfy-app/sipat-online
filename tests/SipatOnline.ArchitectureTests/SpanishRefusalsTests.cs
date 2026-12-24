using System.Text.Json;
using System.Text.RegularExpressions;
using SipatOnline.ArchitectureTests.Scoreboard;

namespace SipatOnline.ArchitectureTests;

/// <summary>
/// The portal shows a refusal as the server says it, and whoever uses it in Spanish reads it through the dictionary
/// (i18n/es.ts). One that is not there comes out in Portuguese in the middle of a page in Spanish.
/// </summary>
public sealed partial class SpanishRefusalsTests
{
    [Fact]
    public void Every_refusal_of_the_server_is_in_the_portal_s_dictionary()
    {
        var known = Key().Matches(RepositoryFiles.Read("src/Web/SipatOnline.Web/src/i18n/es.ts"))
            .Select(key => key.Groups["double"] is { Success: true } written
                ? JsonSerializer.Deserialize<string>(written.Value)!
                : key.Groups["single"].Value.Replace("\\'", "'", StringComparison.Ordinal))
            .ToHashSet(StringComparer.Ordinal);

        var missing = RepositoryFiles.Source(".cs")
            .Where(path => path.EndsWith("Errors.cs", StringComparison.Ordinal))
            .SelectMany(path => SentencesOf(path).Where(sentence => !known.Contains(sentence))
                .Select(sentence => $"{Path.GetFileName(path)}: {sentence}"))
            .Distinct().ToList();

        Assert.True(missing.Count == 0,
            $"Escreva o espanhol em src/Web/SipatOnline.Web/src/i18n/es.ts ({{}} no lugar de cada valor):\n{string.Join('\n', missing)}");
    }

    private static IReadOnlyList<string> SentencesOf(string path)
    {
        try
        {
            return Sentences.In(RepositoryFiles.Read(path));
        }
        catch (FormatException unread)
        {
            throw new FormatException($"{path}: {unread.Message}", unread);
        }
    }

    [Theory]
    [InlineData("""new("video.not_found", "O vídeo não foi encontrado.")""", "O vídeo não foi encontrado.")]
    [InlineData("""new("video.in_use", $"O vídeo \"{title}\" está em {(days == 1 ? "1 dia" : $"{days} dias")}. " + "Tire-o de lá.")""", "O vídeo \"{}\" está em {}. Tire-o de lá.")]
    [InlineData("""new("size", $"{size} MB")""", null)]
    [InlineData("/// <summary>\"O vídeo\" de um comentário.</summary>", null)]
    [InlineData("$\"Use {{chaves}} em {name}.\"", "Use {chaves} em {}.")]
    public void A_sentence_is_read_as_the_dictionary_writes_it(string code, string? sentence) =>
        Assert.Equal(sentence is null ? [] : [sentence], Sentences.In(code));

    [GeneratedRegex("""^\s*(?:(?<double>"(?:[^"\\]|\\.)*")|'(?<single>(?:[^'\\]|\\.)*)'): """, RegexOptions.Multiline)]
    private static partial Regex Key();
}
