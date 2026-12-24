using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Infrastructure.Persistence.Learning.Catalog;

public sealed class CourseCategoryEntityConfiguration : IEntityTypeConfiguration<CourseCategoryEntity>
{
    public void Configure(EntityTypeBuilder<CourseCategoryEntity> builder)
    {
        builder.ToTable("CourseCategories", "learning");
        builder.HasKey(category => category.Id);
        builder.Property(category => category.Name).HasMaxLength(CategoryName.MaximumLength).IsRequired();
        builder.Property(category => category.CreatedAt).IsRequired();
        builder.HasIndex(category => category.Position);
    }
}
