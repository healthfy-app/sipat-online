using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Infrastructure.Catalog;

/// <summary>The trainings that use a video or a game of the library, each once however many times it uses it.</summary>
internal static class UsingTrainings
{
    public static async Task<Page<UsingTraining>> TrainingsUsingAsync(this PlatformDbContext db, IQueryable<Guid> courseIds, ListAsked list, CancellationToken cancellationToken)
    {
        // a company's training goes by the name and the dates the company gave it; a model only has its own name
        var rows = db.PlatformCourses.AsNoTracking().Where(course => courseIds.Contains(course.Id))
            .LeftJoin(db.SipatEvents, course => course.Id, sipat => sipat.CourseId, (course, sipat) => new
            {
                CourseId = course.Id,
                Title = sipat!.Title ?? course.Title,
                course.TenantId,
                SipatEventId = (Guid?)sipat.Id,
                StartsAt = (DateTimeOffset?)sipat.StartsAt,
                EndsAt = (DateTimeOffset?)sipat.EndsAt,
            })
            .LeftJoin(db.Tenants, training => training.TenantId, company => company.Id, (training, company) => new { Training = training, Company = company!.Name });
        if (list.Words is { } words)
        {
            var pattern = SearchPattern.Containing(words);
            rows = rows.Where(row => EF.Functions.ILike(row.Training.Title, pattern, SearchPattern.Escape) || EF.Functions.ILike(row.Company!, pattern, SearchPattern.Escape));
        }

        var (column, down) = list.OrderOr(UsingTraining.Newest);
        var ordered = column switch
        {
            UsingTrainingColumn.Title => rows.By(row => row.Training.Title, down),
            UsingTrainingColumn.Company => rows.ByOptional(row => row.Company, down),
            _ => rows.ByOptional(row => row.Training.StartsAt, down),
        };
        return await ordered.ThenBy(row => row.Training.Title).ThenBy(row => row.Training.CourseId)
            .PageAsync(list.Page, row => new UsingTraining(row.Training.CourseId, row.Training.Title, row.Training.SipatEventId, row.Training.TenantId, row.Company,
                row.Training.StartsAt, row.Training.EndsAt), cancellationToken);
    }
}
