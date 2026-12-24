namespace SipatOnline.Infrastructure.Persistence.Learning.Catalog;

/// <summary>An assunto (a published course of the catalog) that a plan cannot use. No row means the plan can use it.</summary>
public sealed class PlanSubjectExclusionEntity
{
    public int Plan { get; set; }

    public Guid CourseId { get; set; }
}
