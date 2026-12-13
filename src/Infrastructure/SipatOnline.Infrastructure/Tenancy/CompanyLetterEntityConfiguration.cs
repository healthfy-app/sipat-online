using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.Tenancy.Application.Letters;

namespace SipatOnline.Infrastructure.Tenancy;

public sealed class CompanyLetterEntityConfiguration : IEntityTypeConfiguration<CompanyLetterEntity>
{
    public void Configure(EntityTypeBuilder<CompanyLetterEntity> builder)
    {
        builder.ToTable("CompanyLetters", "tenancy");
        builder.HasKey(letter => letter.Id);
        builder.Property(letter => letter.Id).ValueGeneratedNever();
        builder.Property(letter => letter.WrittenBy).HasMaxLength(CompanyLetterRules.AuthorLength).IsRequired();
        builder.Property(letter => letter.CompanyName).HasMaxLength(CompanyLetterRules.NameLength).IsRequired();
        builder.Property(letter => letter.To).HasMaxLength(CompanyLetterRules.ToLength).IsRequired();
        builder.Property(letter => letter.Subject).HasMaxLength(CompanyLetterRules.SubjectLength).IsRequired();
        builder.Property(letter => letter.Text).HasMaxLength(CompanyLetterRules.TextLength).IsRequired();
        builder.HasIndex(letter => new { letter.CompanyId, letter.WrittenAt });
    }
}
