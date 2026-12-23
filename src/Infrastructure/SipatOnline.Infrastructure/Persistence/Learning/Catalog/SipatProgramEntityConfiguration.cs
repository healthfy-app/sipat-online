using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Learning.Catalog;

public sealed class SipatProgramEntityConfiguration : IEntityTypeConfiguration<SipatProgramEntity>
{
    public void Configure(EntityTypeBuilder<SipatProgramEntity> builder)
    {
        builder.ToTable("SipatPrograms", "learning");
        builder.HasKey(program => program.Id);
        builder.Property(program => program.Id).ValueGeneratedNever();
        builder.Property(program => program.Title).HasMaxLength(200).IsRequired();
        builder.Property(program => program.DaysJson).IsRequired();
        builder.Property(program => program.CreatedAt).IsRequired();
    }
}
