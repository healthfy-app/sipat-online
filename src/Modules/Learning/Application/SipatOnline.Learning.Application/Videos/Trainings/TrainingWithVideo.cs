using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Videos.Trainings;

/// <summary>A training a video of the library is in: a company's, on its dates, or a model of the operation, which has neither.</summary>
public sealed record TrainingWithVideo(
    Guid CourseId, string Title, Guid? SipatEventId, Guid? CompanyId, string? Company, DateTimeOffset? StartsAt, DateTimeOffset? EndsAt)
{
    public static ColumnOrder<TrainingWithVideoColumn> Newest { get; } = new(TrainingWithVideoColumn.StartsAt, true);
}
