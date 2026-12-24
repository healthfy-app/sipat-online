namespace SipatOnline.Learning.Application.Certificates.Archive;

/// <summary>What the work on the certificates tells whoever looks after the platform.</summary>
public interface ICertificateArchiveLog
{
    void Issued(int count);

    /// <summary>Only who it is of and the kind of failure are told: the message of one could carry what is kept of the person.</summary>
    void NotIssued(Guid participantId, Exception failure);

    /// <summary>Saved or moved.</summary>
    void Placed(int count);

    void NotPlaced(Guid certificateId, Exception failure);

    void NotRead(Guid certificateId, Exception failure);
}
