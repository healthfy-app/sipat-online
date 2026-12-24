namespace SipatOnline.Tenancy.Application.Quotes;

/// <summary>
/// What each plan adds to the one before, in the words of the site (src/Site/src/plans.ts): the quote that goes by e-mail
/// says the same as the one the site draws, and a test keeps the two equal.
/// </summary>
public static class PlanOfferWords
{
    private const string NoInstall = "Sem instalar aplicativo: abre no navegador do celular e do computador";

    public static readonly IReadOnlyList<PlanOffer> All =
    [
        new(CompanyPlan.Bronze, "Treinamentos prontos, no ar na data que você escolher.",
        [
            "Treinamentos prontos da SIPAT Online",
            "Escolha a data e publique na hora",
            "Relatório por dia de quem assistiu",
            "Certificado padrão para cada pessoa",
        ]),
        new(CompanyPlan.Prata, "Monte a SIPAT do jeito da sua empresa.",
        [
            "Monte a semana vídeo a vídeo, dia a dia",
            "Datas, publicação e encerramento",
            "Nome e capa do treinamento",
            "Um treinamento para cada unidade e setor",
            "Duplique um treinamento inteiro",
        ]),
        new(CompanyPlan.Ouro, "A SIPAT com a marca da sua empresa.",
        [
            "Logo e cores da empresa no portal",
            "A capa da campanha na tela de entrada",
            "Certificado com a cara da empresa",
        ]),
        new(CompanyPlan.Diamante, "Tudo, com jogos, ranking, vídeos próprios e chat.",
        [
            "Mais de 200 jogos e quiz entre os vídeos",
            "Ranking de pessoas, setores e unidades",
            "Vídeos da própria empresa, 20 GB",
            "Comentários embaixo dos vídeos",
            "Chat da empresa, com moderação",
        ]),
    ];

    public static PlanOffer Of(CompanyPlan plan) => All.Single(offer => offer.Plan == plan);

    /// <summary>Everything a plan includes: each plan has all of the one before.</summary>
    public static IReadOnlyList<string> Included(CompanyPlan plan) =>
        [.. All.Where(offer => offer.Plan <= plan).SelectMany(offer => offer.Features), NoInstall];
}
