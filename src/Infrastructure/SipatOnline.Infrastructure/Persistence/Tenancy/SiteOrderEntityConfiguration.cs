using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.Tenancy.Domain.Orders;
using SipatOnline.Tenancy.Domain.Quotes;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Infrastructure.Persistence.Tenancy;

public sealed class SiteOrderEntityConfiguration : IEntityTypeConfiguration<SiteOrderEntity>
{
    public void Configure(EntityTypeBuilder<SiteOrderEntity> builder)
    {
        builder.ToTable("SiteOrders", "tenancy");
        builder.HasKey(order => order.Id);
        builder.Property(order => order.Id).ValueGeneratedNever();
        builder.Property(order => order.Value).HasPrecision(12, 2);
        builder.Property(order => order.Cnpj).HasMaxLength(SiteOrderRules.CnpjLength).IsRequired();
        builder.Property(order => order.Company).HasMaxLength(TenantName.MaximumLength).IsRequired();
        builder.Property(order => order.Key).HasMaxLength(TenantKey.MaximumLength).IsRequired();
        builder.Property(order => order.Name).HasMaxLength(QuoteRequestRules.NameLength).IsRequired();
        builder.Property(order => order.Email).HasMaxLength(QuoteRequestRules.EmailLength).IsRequired();
        builder.Property(order => order.Phone).HasMaxLength(SiteOrderRules.PhoneLength).IsRequired();
        builder.Property(order => order.ChargeId).HasMaxLength(SiteOrderRules.ChargeIdLength);
        builder.Property(order => order.ChargePageUrl).HasMaxLength(SiteOrderRules.AddressLength);
        builder.Property(order => order.BoletoUrl).HasMaxLength(SiteOrderRules.AddressLength);
        builder.Property(order => order.PixCode).HasMaxLength(SiteOrderRules.PixCodeLength);
        builder.Property(order => order.BoletoLine).HasMaxLength(SiteOrderRules.BoletoLineLength);
        builder.HasIndex(order => order.CreatedAt);
    }
}
