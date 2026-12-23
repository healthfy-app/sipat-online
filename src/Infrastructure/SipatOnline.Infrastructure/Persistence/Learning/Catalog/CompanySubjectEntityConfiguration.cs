using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Learning.Catalog;

public sealed class CompanySubjectEntityConfiguration : IEntityTypeConfiguration<CompanySubjectEntity>
{
    public void Configure(EntityTypeBuilder<CompanySubjectEntity> builder)
    {
        builder.ToTable("CompanySubjects", "tenancy");
        builder.HasKey(item => item.CourseId);
        builder.Property(item => item.CourseId).ValueGeneratedNever();
        builder.HasIndex(item => item.TenantId);
    }
}
