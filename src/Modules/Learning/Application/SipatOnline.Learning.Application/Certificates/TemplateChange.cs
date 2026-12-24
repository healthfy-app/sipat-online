namespace SipatOnline.Learning.Application.Certificates;

/// <summary>What is asked of a company's certificate template, place by place.</summary>
public sealed record TemplateChange(PictureChange Cover, PictureChange Emblem, PictureChange Footer)
{
    /// <summary>The pictures from now on.</summary>
    public CertificateTemplate Over(CertificateTemplate now) => new(Cover.Over(now.Cover), Emblem.Over(now.Emblem), Footer.Over(now.Footer));
}
