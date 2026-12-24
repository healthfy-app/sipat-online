using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Learning.Videos;

public sealed class CompanyVideoEntityConfiguration : IEntityTypeConfiguration<CompanyVideoEntity>
{
    public void Configure(EntityTypeBuilder<CompanyVideoEntity> builder)
    {
        builder.ToTable("CompanyVideos", "tenancy");
        builder.HasKey(item => new { item.VideoId, item.TenantId });
        builder.HasIndex(item => item.TenantId);
    }
}
