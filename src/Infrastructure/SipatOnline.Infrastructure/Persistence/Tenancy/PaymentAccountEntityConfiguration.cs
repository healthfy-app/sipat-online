using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Tenancy;

public sealed class PaymentAccountEntityConfiguration : IEntityTypeConfiguration<PaymentAccountEntity>
{
    public void Configure(EntityTypeBuilder<PaymentAccountEntity> builder)
    {
        builder.ToTable("PaymentAccounts", "tenancy");
        builder.HasKey(account => account.Id);
        builder.Property(account => account.Id).ValueGeneratedNever();
        builder.Property(account => account.Seal).HasMaxLength(PaymentAccountEntity.SealLength).IsRequired();
    }
}
