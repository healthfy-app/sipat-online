using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Ranking;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Infrastructure.Persistence.Tenancy;

public sealed class TenantEntityConfiguration : IEntityTypeConfiguration<TenantEntity>
{
    public void Configure(EntityTypeBuilder<TenantEntity> builder)
    {
        builder.ToTable("Tenants", "tenancy");
        builder.HasKey(tenant => tenant.Id);
        builder.Property(tenant => tenant.Id).ValueGeneratedNever();
        builder.Property(tenant => tenant.Key).HasMaxLength(TenantKey.MaximumLength).IsRequired();
        builder.Property(tenant => tenant.Name).HasMaxLength(TenantName.MaximumLength).IsRequired();
        builder.Property(tenant => tenant.LogoReference).HasMaxLength(2048);
        builder.Property(tenant => tenant.PortalBannerContentType).HasMaxLength(32);
        builder.Property(tenant => tenant.PortalBannerVersion).HasMaxLength(16)
            .HasComputedColumnSql("left(encode(sha256(\"PortalBannerData\"), 'hex'), 16)", stored: true);
        builder.Property(tenant => tenant.PrimaryColor).HasMaxLength(7).IsRequired();
        builder.Property(tenant => tenant.SecondaryColor).HasMaxLength(7).IsRequired();
        // a company has no domain of its own: the column goes once no version in use reads it
        builder.Property<string>("CustomDomain").HasMaxLength(253);
        builder.Property(tenant => tenant.RankingPrize).HasMaxLength(RankingSettings.MaximumPrizeLength);
        builder.Property(tenant => tenant.Contact).HasMaxLength(PlaceText.ContactLength);
        builder.Property(tenant => tenant.Address).HasMaxLength(PlaceText.AddressLength);
        builder.Property(tenant => tenant.AccessUntil).HasColumnType("date");
        builder.Property(tenant => tenant.CreatedAt).IsRequired();
        builder.Property(tenant => tenant.IsActive).IsRequired();
        builder.Property(tenant => tenant.Cnpj).HasMaxLength(Cnpj.Length);
        builder.HasIndex(tenant => tenant.PartnerId);
        // one demonstration per partner, kept by the database: two clicks at once cannot open two
        builder.HasIndex(tenant => tenant.PartnerId, "IX_Tenants_PartnerDemo")
            .IsUnique()
            .HasFilter("\"IsDemo\" AND \"PartnerId\" IS NOT NULL");
        builder.HasOne<TenantEntity>().WithMany().HasForeignKey(tenant => tenant.PartnerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(tenant => tenant.Key).IsUnique();
        builder.HasIndex("CustomDomain")
            .IsUnique()
            .HasFilter("\"CustomDomain\" IS NOT NULL");
    }
}
