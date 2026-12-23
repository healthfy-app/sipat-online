using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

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
