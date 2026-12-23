using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.Tenancy.Domain.Letters;

namespace SipatOnline.Infrastructure.Persistence.Tenancy;

public sealed class CompanyLetterEntityConfiguration : IEntityTypeConfiguration<CompanyLetterEntity>
{
    public void Configure(EntityTypeBuilder<CompanyLetterEntity> builder)
    {
        builder.ToTable("CompanyLetters", "tenancy");
        builder.HasKey(letter => letter.Id);
        builder.Property(letter => letter.Id).ValueGeneratedNever();
        builder.Property(letter => letter.WrittenBy).HasMaxLength(CompanyLetterLengths.Author).IsRequired();
        builder.Property(letter => letter.CompanyName).HasMaxLength(CompanyLetterLengths.CompanyName).IsRequired();
        builder.Property(letter => letter.To).HasMaxLength(CompanyLetterLengths.To).IsRequired();
        builder.Property(letter => letter.Subject).HasMaxLength(CompanyLetterLengths.Subject).IsRequired();
        builder.Property(letter => letter.Text).HasMaxLength(CompanyLetterLengths.Text).IsRequired();
        builder.HasIndex(letter => new { letter.CompanyId, letter.WrittenAt });
    }
}
