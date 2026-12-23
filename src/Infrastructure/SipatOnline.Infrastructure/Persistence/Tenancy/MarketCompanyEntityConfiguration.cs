using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Tenancy.Domain.Market;

namespace SipatOnline.Infrastructure.Persistence.Tenancy;

public sealed class MarketCompanyEntityConfiguration : IEntityTypeConfiguration<MarketCompanyEntity>
{
    public void Configure(EntityTypeBuilder<MarketCompanyEntity> builder)
    {
        builder.ToTable("MarketCompanies", "tenancy");
        builder.HasKey(company => company.Id);
        builder.Property(company => company.Id).ValueGeneratedNever();
        builder.Property(company => company.Name).HasMaxLength(MarketCompanyLengths.Name).IsRequired();
        builder.Property(company => company.Contact).HasMaxLength(MarketCompanyLengths.Contact);
        builder.Property(company => company.Source).HasMaxLength(MarketCompanyLengths.Source).IsRequired();
        builder.Property(company => company.SourceUrl).HasMaxLength(MarketCompanyLengths.SourceUrl);
        builder.Property(company => company.Note).HasMaxLength(MarketCompanyLengths.Note);
        builder.Property(company => company.Address).HasMaxLength(PlaceText.AddressLength);
        builder.HasIndex(company => company.CityCode);
    }
}
