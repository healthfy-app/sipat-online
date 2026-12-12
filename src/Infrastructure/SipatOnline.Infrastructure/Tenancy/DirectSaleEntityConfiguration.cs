using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.Tenancy.Application.Finance;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Infrastructure.Tenancy;

public sealed class DirectSaleEntityConfiguration : IEntityTypeConfiguration<DirectSaleEntity>
{
    public void Configure(EntityTypeBuilder<DirectSaleEntity> builder)
    {
        builder.ToTable("DirectSales", "tenancy");
        builder.HasKey(sale => sale.Id);
        builder.Property(sale => sale.Id).ValueGeneratedNever();
        builder.Property(sale => sale.Company).HasMaxLength(TenantName.MaximumLength).IsRequired();
        builder.Property(sale => sale.Value).HasPrecision(12, 2);
        builder.Property(sale => sale.Note).HasMaxLength(DirectSaleRules.NoteLength);
        builder.HasIndex(sale => sale.Day);
    }
}
