using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Learning.Certificates;

public sealed class CertificateTemplateConfiguration : IEntityTypeConfiguration<CertificateTemplateEntity>
{
    public void Configure(EntityTypeBuilder<CertificateTemplateEntity> builder)
    {
        builder.ToTable("CertificateTemplates", "learning");
        builder.HasKey(item => item.Id);
        builder.HasIndex(item => item.TenantId);
        builder.Property(item => item.CoverContentType).HasMaxLength(50);
        builder.Property(item => item.EmblemContentType).HasMaxLength(50);
        builder.Property(item => item.FooterContentType).HasMaxLength(50);
    }
}
