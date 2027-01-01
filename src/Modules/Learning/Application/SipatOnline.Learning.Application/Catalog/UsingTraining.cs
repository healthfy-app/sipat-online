using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>A training that uses something of the library, a video or a game: a company's, on its dates, or a model of the operation, which has neither.</summary>
public sealed record UsingTraining(
    Guid CourseId, string Title, Guid? SipatEventId, Guid? CompanyId, string? Company, DateTimeOffset? StartsAt, DateTimeOffset? EndsAt)
{
    public static ColumnOrder<UsingTrainingColumn> Newest { get; } = new(UsingTrainingColumn.StartsAt, true);
}
