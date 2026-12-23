namespace SipatOnline.Learning.Application.Certificates.Archive;

/// <summary>What the work on the certificates tells whoever looks after the platform.</summary>
public interface ICertificateArchiveLog
{
    void Issued(int count);

    /// <summary>Saved or moved.</summary>
    void Placed(int count);

    void NotPlaced(Guid certificateId, Exception failure);

    void NotRead(Guid certificateId, Exception failure);
}
