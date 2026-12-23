using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Tenancy;

public sealed class SiteMailEntityConfiguration : IEntityTypeConfiguration<SiteMailEntity>
{
    public void Configure(EntityTypeBuilder<SiteMailEntity> builder)
    {
        builder.ToTable("SiteMails", "tenancy");
        builder.HasKey(mail => mail.Id);
        builder.Property(mail => mail.Id).ValueGeneratedNever();
        builder.Property(mail => mail.LastError).HasMaxLength(SiteMailEntity.ErrorLength);
        builder.HasIndex(mail => new { mail.Kind, mail.Reference }).IsUnique();
        builder.HasIndex(mail => mail.DueAt);
    }
}
