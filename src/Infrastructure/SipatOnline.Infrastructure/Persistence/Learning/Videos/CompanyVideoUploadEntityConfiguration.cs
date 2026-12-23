using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Learning.Videos;

public sealed class CompanyVideoUploadEntityConfiguration : IEntityTypeConfiguration<CompanyVideoUploadEntity>
{
    public void Configure(EntityTypeBuilder<CompanyVideoUploadEntity> builder)
    {
        builder.ToTable("CompanyVideoUploads", "tenancy");
        builder.HasKey(item => item.VideoId);
        builder.HasIndex(item => item.TenantId);
    }
}
