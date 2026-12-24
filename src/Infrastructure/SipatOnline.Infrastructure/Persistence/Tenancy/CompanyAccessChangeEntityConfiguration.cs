using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Tenancy;

public sealed class CompanyAccessChangeEntityConfiguration : IEntityTypeConfiguration<CompanyAccessChangeEntity>
{
    public void Configure(EntityTypeBuilder<CompanyAccessChangeEntity> builder)
    {
        builder.ToTable("CompanyAccessChanges", "tenancy");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.Property(item => item.ActorId).HasMaxLength(128).IsRequired();
        builder.Property(item => item.Reason).HasMaxLength(200);
        builder.HasIndex(item => new { item.TenantId, item.ChangedAt });
    }
}
