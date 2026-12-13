using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Tenancy.Application.Market;

namespace SipatOnline.Infrastructure.Tenancy;

public sealed class MarketCompanyEntityConfiguration : IEntityTypeConfiguration<MarketCompanyEntity>
{
    public void Configure(EntityTypeBuilder<MarketCompanyEntity> builder)
    {
        builder.ToTable("MarketCompanies", "tenancy");
        builder.HasKey(company => company.Id);
        builder.Property(company => company.Id).ValueGeneratedNever();
        builder.Property(company => company.Name).HasMaxLength(MarketCompanyRules.NameLength).IsRequired();
        builder.Property(company => company.Contact).HasMaxLength(MarketCompanyRules.ContactLength);
        builder.Property(company => company.Source).HasMaxLength(MarketCompanyRules.SourceLength).IsRequired();
        builder.Property(company => company.SourceUrl).HasMaxLength(MarketCompanyRules.SourceUrlLength);
        builder.Property(company => company.Note).HasMaxLength(MarketCompanyRules.NoteLength);
        builder.Property(company => company.Address).HasMaxLength(PlaceText.AddressLength);
        builder.HasIndex(company => company.CityCode);
    }
}
