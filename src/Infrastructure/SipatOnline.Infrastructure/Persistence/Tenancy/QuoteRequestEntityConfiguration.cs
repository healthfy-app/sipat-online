using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.Tenancy.Domain.Contacts;
using SipatOnline.Tenancy.Domain.Quotes;

namespace SipatOnline.Infrastructure.Persistence.Tenancy;

public sealed class QuoteRequestEntityConfiguration : IEntityTypeConfiguration<QuoteRequestEntity>
{
    public void Configure(EntityTypeBuilder<QuoteRequestEntity> builder)
    {
        builder.ToTable("QuoteRequests", "tenancy");
        builder.HasKey(request => request.Id);
        builder.Property(request => request.Id).ValueGeneratedNever();
        builder.Property(request => request.Name).HasMaxLength(ContactRules.NameLength).IsRequired();
        builder.Property(request => request.Email).HasMaxLength(ContactRules.EmailLength).IsRequired();
        builder.Property(request => request.Company).HasMaxLength(QuoteRequestRules.CompanyLength);
        builder.Property(request => request.Cnpj).HasMaxLength(QuoteRequestRules.CnpjLength);
        builder.Property(request => request.Value).HasPrecision(12, 2);
        builder.Property(request => request.Number).HasMaxLength(QuoteRequestRules.NumberLength).IsRequired();
        builder.Property(request => request.Delivery).HasMaxLength(QuoteRequestRules.DeliveryLength).IsRequired();
        builder.Property(request => request.Origin).HasMaxLength(QuoteRequestRules.OriginLength).IsRequired();
        builder.HasIndex(request => request.RequestedAt);
    }
}
