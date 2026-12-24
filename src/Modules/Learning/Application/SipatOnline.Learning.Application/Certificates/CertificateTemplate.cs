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
}
