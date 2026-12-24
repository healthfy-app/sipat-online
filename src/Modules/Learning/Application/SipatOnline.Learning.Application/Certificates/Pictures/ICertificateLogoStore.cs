namespace SipatOnline.Learning.Application.Certificates.Pictures;

/// <summary>The logo the operation sets for a company's certificates.</summary>
public interface ICertificateLogoStore
{
    /// <summary>The logo as it was sent, a PNG; null without one.</summary>
    Task<byte[]?> FindAsync(Guid companyId, CancellationToken cancellationToken);

    /// <summary>Its size, which versions its address; null without one.</summary>
    Task<int?> SizeAsync(Guid companyId, CancellationToken cancellationToken);

    /// <summary>Puts this PNG in the place of the one there is, kept by the commit of the caller's transaction.</summary>
    Task SetAsync(Guid companyId, byte[] png, CancellationToken cancellationToken);
}
