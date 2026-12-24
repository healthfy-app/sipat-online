namespace SipatOnline.Learning.Application.Certificates;

/// <summary>What is asked of one place of a certificate template: a new picture, the one there taken out, or nothing.</summary>
public sealed record PictureChange(CertificateLogo? Sent, bool Removed)
{
    /// <summary>The picture of the place from now on.</summary>
    public CertificateLogo? Over(CertificateLogo? now) => Sent ?? (Removed ? null : now);
}
