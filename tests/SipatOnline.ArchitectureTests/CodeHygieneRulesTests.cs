using SipatOnline.ArchitectureTests.Scoreboard;

namespace SipatOnline.ArchitectureTests;

/// <summary>What the text rules of the scoreboard find, and what they leave alone.</summary>
public sealed class CodeHygieneRulesTests
{
    [Theory]
    [InlineData("const red = '#abc123';", 1)]
    [InlineData("<p className=\"text-[#abc]\" />", 1)]
    [InlineData("border: '1px solid #aabbccdd'", 1)]
    [InlineData("// ver o PR #465", 0)]
    [InlineData("/* a cor #abc saiu\n daqui */", 0)]
    [InlineData("<a href=\"#cada\">", 0)]
    [InlineData("<Link to={'#cada'}>", 0)]
    public void A_colour_is_told_from_what_only_looks_like_one(string code, int found) => Assert.Equal(found, CodeHygieneRules.ColorsIn(code));

    [Theory]
    [InlineData("plan === 'Ouro'", 1)]
    [InlineData("params.get('plano') === 'ouro'", 1)]
    [InlineData("'Faça upgrade para o Diamante'", 1)]
    [InlineData("'Diamante: tudo'", 1)]
    [InlineData("<button>Subir para o Diamante</button>", 1)]
    [InlineData("metal.Ouro", 0)]
    [InlineData("{ Ouro: 'bg-gold', Prata: { fill: 1 } }", 0)]
    [InlineData("// o Diamante tem tudo", 0)]
    public void A_plan_is_found_inside_a_sentence_too(string code, int found) => Assert.Equal(found, CodeHygieneRules.PlanNamesIn(code));

    [Theory]
    [InlineData("$\"a partir do plano Ouro\"", 1)]
    [InlineData("$\"a partir do plano {CompanyPlan.Ouro}\"", 0)]
    [InlineData("PlanFeature.Grid => CompanyPlan.Prata,", 0)]
    [InlineData("Prata = 2,", 0)]
    public void In_the_server_a_plan_counts_only_inside_a_text(string code, int found) => Assert.Equal(found, CodeHygieneRules.PlanTextsIn(code));

    [Theory]
    [InlineData("'https://sipatonline.com'", 1)]
    [InlineData("'veja https://sipatonline.com'", 1)]
    [InlineData("$\"https://{host}/entrar\"", 1)]
    [InlineData("'http://www.w3.org/2000/svg'", 0)]
    [InlineData("// https://sipatonline.com", 0)]
    [InlineData("/// <summary>As https://sipatonline.com.</summary>", 0)]
    public void An_address_is_found_in_the_middle_of_a_text_too(string code, int found) => Assert.Equal(found, CodeHygieneRules.UrlsIn(code));

    [Theory]
    [InlineData("return new DomainError(\"a.b\", \"Não foi possível salvar.\");", 1)]
    [InlineData("$\"{name} já está aqui.\"", 1)]
    [InlineData("// \"Não foi possível\" é o que a tela diz", 0)]
    [InlineData("[LoggerMessage(LogLevel.Warning, \"O vídeo {Id} não abriu\")]", 0)]
    [InlineData("\"learning.video.not_found\"", 0)]
    public void A_text_for_people_is_told_from_a_comment_and_from_the_log(string code, int found) => Assert.Equal(found, CodeHygieneRules.TextsIn(code));
}
