using System.Text.Json;
using System.Text.RegularExpressions;
using SipatOnline.ArchitectureTests.Scoreboard;

namespace SipatOnline.ArchitectureTests;

/// <summary>
/// The portal shows a refusal, or a word of one of our catalogues, as the server says it, and whoever uses it in Spanish
/// reads it through the dictionary (i18n/es.ts). What is not there comes out in Portuguese in the middle of a page in Spanish.
/// </summary>
public sealed partial class SpanishRefusalsTests
{
    /// <summary>The catalogues that no page of the portal shows, and where what they say goes instead.</summary>
    private static readonly IReadOnlyDictionary<string, string> OffThePages = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["AsaasWords.cs"] = "cobrança no Asaas e registro do servidor",
        ["CaptionNoiseWords.cs"] = "o que se procura dentro de uma legenda",
        ["CertificateZipNames.cs"] = "nomes de arquivo dentro do .zip",
        ["EntryWords.cs"] = "auditoria, que nenhuma tela mostra",
        ["MarketWords.cs"] = "auditoria, que nenhuma tela mostra",
        ["MoneyInWords.cs"] = "orçamento em PDF",
        ["OrderWords.cs"] = "e-mails do site e orçamento em PDF",
        ["PasswordHelpWords.cs"] = "mensagem em nome da pessoa: a tela a mostra como foi escrita",
        ["PlanOfferWords.cs"] = "orçamento em PDF",
        ["RankingWords.cs"] = "auditoria, que nenhuma tela mostra",
        ["SiteMailWords.cs"] = "e-mails do site e a fila deles",
    };

    [Fact]
    public void What_the_server_says_on_a_page_is_in_the_portal_s_dictionary()
    {
        var known = Key().Matches(RepositoryFiles.Read("src/Web/SipatOnline.Web/src/i18n/es.ts"))
            .Select(key => key.Groups["double"] is { Success: true } written
                ? JsonSerializer.Deserialize<string>(written.Value)!
                : key.Groups["single"].Value.Replace("\\'", "'", StringComparison.Ordinal))
            .ToHashSet(StringComparer.Ordinal);

        var missing = RepositoryFiles.Source(".cs")
            .Where(path => path.EndsWith("Errors.cs", StringComparison.Ordinal) || (IsCatalogue(path) && !OffThePages.ContainsKey(Path.GetFileName(path))))
            .SelectMany(path => SentencesOf(path).Where(sentence => !IsIn(known, sentence))
                .Select(sentence => $"{Path.GetFileName(path)}: {sentence}"))
            .Distinct().ToList();

        Assert.True(missing.Count == 0,
            "Escreva o espanhol em src/Web/SipatOnline.Web/src/i18n/es.ts ({} no lugar de cada valor); o catálogo que nenhuma tela mostra "
            + $"vai para {nameof(OffThePages)}, com o motivo:\n{string.Join('\n', missing)}");
    }

    [Fact]
    public void Every_catalogue_off_the_pages_is_one_we_have()
    {
        var gone = OffThePages.Keys.Except(RepositoryFiles.Source(".cs").Where(IsCatalogue).Select(path => Path.GetFileName(path)), StringComparer.Ordinal).ToList();
        Assert.True(gone.Count == 0, $"Tire da lista {nameof(OffThePages)}, que já não existe: {string.Join(", ", gone)}");
    }

    /// <summary>Where a module keeps what it says of a subject, besides refusing.</summary>
    private static bool IsCatalogue(string path) =>
        (path.StartsWith("src/Modules/", StringComparison.Ordinal) || path.StartsWith("src/BuildingBlocks/", StringComparison.Ordinal))
        && (path.EndsWith("Words.cs", StringComparison.Ordinal) || path.EndsWith("Names.cs", StringComparison.Ordinal));

    /// <summary>What goes after a name ("A capa" deve ser uma imagem PNG ou JPEG.) is there with the place of the name before it.</summary>
    private static bool IsIn(HashSet<string> known, string sentence) =>
        known.Contains(sentence) || (char.IsLower(sentence[0]) && known.Contains($"{{}} {sentence}"));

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
    [InlineData("""    [GeneratedRegex("^(Dia|Módulo) [0-9]+$")]""", null)]
    [InlineData("$\"Use {{chaves}} em {name}.\"", "Use {chaves} em {}.")]
    public void A_sentence_is_read_as_the_dictionary_writes_it(string code, string? sentence) =>
        Assert.Equal(sentence is null ? [] : [sentence], Sentences.In(code));

    [GeneratedRegex("""^\s*(?:(?<double>"(?:[^"\\]|\\.)*")|'(?<single>(?:[^'\\]|\\.)*)'): """, RegexOptions.Multiline)]
    private static partial Regex Key();
}
