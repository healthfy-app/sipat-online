using SipatOnline.Learning.Domain.Certificates;

namespace SipatOnline.Learning.Application.Certificates;

/// <summary>What is said of a company's certificate: its places, what changed in it, and who the preview is made out to.</summary>
public static class CertificateWords
{
    /// <summary>The places a picture may take, as a refusal starts: "A capa deve ter até 1 MB."</summary>
    public const string Cover = "A capa";

    public const string Emblem = "O emblema";

    public const string Footer = "A imagem do rodapé";

    /// <summary>The preview is of somebody made up, in a made-up training.</summary>
    public const string SampleHolder = "Maria Aparecida da Silva";

    public static IReadOnlyList<string> SampleSubjects { get; } =
        ["Segurança em primeiro lugar", "Ergonomia no dia a dia", "Saúde e bem-estar", "Prevenção de acidentes", "Primeiros socorros"];

    public static string SampleTraining(int year) => $"SIPAT {year}";

    /// <summary>For the history: what changed, as "capa enviada, emblema removido"; empty when nothing did.</summary>
    public static string Changed(CertificateTemplate before, CertificateTemplate now) => string.Join(", ", new[]
    {
        Told(before.Cover, now.Cover, "capa enviada", "capa removida"),
        Told(before.Emblem, now.Emblem, "emblema enviado", "emblema removido"),
        Told(before.Footer, now.Footer, "rodapé enviado", "rodapé removido"),
    }.OfType<string>());

    private static string? Told(CertificateLogo? before, CertificateLogo? now, string sent, string removed) =>
        now == before ? null : now is null ? removed : sent;
}
