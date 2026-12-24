namespace SipatOnline.Learning.Application.Certificates;

/// <summary>
/// The pictures a company puts on its certificates: a cover across the top, an emblem and a picture in the footer. A
/// certificate keeps the pictures it was issued with; a place that was empty then takes the company's picture of now.
/// </summary>
public sealed record CertificateTemplate(CertificateLogo? Cover, CertificateLogo? Emblem, CertificateLogo? Footer)
{
    /// <summary>No picture at all: it is as having no template.</summary>
    public static readonly CertificateTemplate Empty = new(null, null, null);

    /// <summary>Every place has its picture: nothing sent later goes in.</summary>
    public bool IsFull => Cover is not null && Emblem is not null && Footer is not null;

    /// <summary>These pictures, with the places left empty taken by the ones of <paramref name="current"/>.</summary>
    public CertificateTemplate FilledWith(CertificateTemplate current) =>
        new(Cover ?? current.Cover, Emblem ?? current.Emblem, Footer ?? current.Footer);

    /// <summary>For the history: what changed since, as "capa enviada, emblema removido"; empty when nothing did.</summary>
    public string Since(CertificateTemplate before) => string.Join(", ", new[]
    {
        Told(before.Cover, Cover, "capa enviada", "capa removida"),
        Told(before.Emblem, Emblem, "emblema enviado", "emblema removido"),
        Told(before.Footer, Footer, "rodapé enviado", "rodapé removido"),
    }.OfType<string>());

    private static string? Told(CertificateLogo? before, CertificateLogo? now, string sent, string removed) =>
        now == before ? null : now is null ? removed : sent;
}
