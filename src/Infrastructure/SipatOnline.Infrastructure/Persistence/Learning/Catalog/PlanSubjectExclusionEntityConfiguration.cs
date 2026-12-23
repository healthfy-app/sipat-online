using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Learning.Catalog;

public sealed class PlanSubjectExclusionEntityConfiguration : IEntityTypeConfiguration<PlanSubjectExclusionEntity>
{
    public void Configure(EntityTypeBuilder<PlanSubjectExclusionEntity> builder)
    {
        builder.ToTable("PlanSubjectExclusions", "tenancy");
        builder.HasKey(item => new { item.Plan, item.CourseId });
    }
}
