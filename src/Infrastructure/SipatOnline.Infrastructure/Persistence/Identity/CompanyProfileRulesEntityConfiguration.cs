using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.Infrastructure.Persistence.Tenancy;

namespace SipatOnline.Infrastructure.Persistence.Identity;

public sealed class CompanyProfileRulesEntityConfiguration : IEntityTypeConfiguration<CompanyProfileRulesEntity>
{
    public void Configure(EntityTypeBuilder<CompanyProfileRulesEntity> builder)
    {
        builder.ToTable("CompanyProfileRules", "identity");
        builder.HasKey(rules => rules.TenantId);
        builder.Property(rules => rules.TenantId).ValueGeneratedNever();
        builder.HasOne<TenantEntity>()
            .WithMany()
            .HasForeignKey(rules => rules.TenantId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired();
    }
}
