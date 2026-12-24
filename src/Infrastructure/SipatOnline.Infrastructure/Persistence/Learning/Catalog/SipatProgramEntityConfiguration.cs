using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Infrastructure.Persistence.Learning.Catalog;

public sealed class SipatProgramEntityConfiguration : IEntityTypeConfiguration<SipatProgramEntity>
{
    public void Configure(EntityTypeBuilder<SipatProgramEntity> builder)
    {
        builder.ToTable("SipatPrograms", "learning");
        builder.HasKey(program => program.Id);
        builder.Property(program => program.Id).ValueGeneratedNever();
        builder.Property(program => program.Title).HasMaxLength(ProgramLimits.MaximumTitleLength).IsRequired();
        builder.Property(program => program.DaysJson).IsRequired();
        builder.Property(program => program.CreatedAt).IsRequired();
    }
}
