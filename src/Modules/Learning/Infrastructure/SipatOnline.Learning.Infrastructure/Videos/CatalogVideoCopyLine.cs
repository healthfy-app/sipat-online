using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Infrastructure.Videos;

public sealed record CatalogVideoCopyLine(
    Guid VideoId,
    string Title,
    CatalogVideoCopyStatus Status,
    double Mbps,
    bool TooHeavy,
    string? Error = null)
{
    public bool Copied => Status == CatalogVideoCopyStatus.Copied;
}
