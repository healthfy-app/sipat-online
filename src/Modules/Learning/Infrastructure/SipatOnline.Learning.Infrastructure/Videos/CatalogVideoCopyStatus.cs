using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Infrastructure.Videos;

public enum CatalogVideoCopyStatus
{
    Copied,
    SourceMissing,
    SaveFailed
}
