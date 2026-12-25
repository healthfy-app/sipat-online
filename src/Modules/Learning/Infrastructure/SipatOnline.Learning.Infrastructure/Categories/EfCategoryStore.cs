using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Categories;

namespace SipatOnline.Learning.Infrastructure.Categories;

public sealed class EfCategoryStore(PlatformDbContext db) : ICategoryStore
{
    public async Task<IReadOnlyList<CourseCategory>> ListAsync(CancellationToken cancellationToken) =>
        await db.CourseCategories.AsNoTracking().OrderBy(category => category.Position).ThenBy(category => category.Name)
            .Select(category => new CourseCategory(category.Id, category.Name)).ToArrayAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, int>> CourseCountsAsync(CancellationToken cancellationToken) =>
        await db.PlatformCourses.AsNoTracking().Where(course => course.CategoryId != null)
            .GroupBy(course => course.CategoryId!.Value)
            .Select(category => new { Id = category.Key, Count = category.Count() })
            .ToDictionaryAsync(category => category.Id, category => category.Count, cancellationToken);

    public Task<bool> ExistsAsync(Guid categoryId, CancellationToken cancellationToken) =>
        db.CourseCategories.AnyAsync(category => category.Id == categoryId, cancellationToken);

    public async Task<bool> HoldAsync(Guid categoryId, CancellationToken cancellationToken) =>
        (await db.Database.SqlQuery<Guid>(
            $"""SELECT "Id" AS "Value" FROM learning."CourseCategories" WHERE "Id" = {categoryId} FOR KEY SHARE""")
            .ToListAsync(cancellationToken)).Count > 0;

    public async Task<CourseCategory?> HoldNamedAsync(string name, Guid? except, CancellationToken cancellationToken)
    {
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended('sipat.category-names', 0))", cancellationToken);
        return await db.CourseCategories.AsNoTracking().Where(category => category.Name.ToLower() == name.ToLower() && category.Id != except)
            .Select(category => new CourseCategory(category.Id, category.Name)).FirstOrDefaultAsync(cancellationToken);
    }

    public async Task AddAsync(CourseCategory category, DateTimeOffset at, CancellationToken cancellationToken)
    {
        var last = await db.CourseCategories.MaxAsync(item => (int?)item.Position, cancellationToken) ?? -1;
        db.CourseCategories.Add(new CourseCategoryEntity { Id = category.Id, Name = category.Name, Position = last + 1, CreatedAt = at });
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> RenameAsync(CourseCategory category, CancellationToken cancellationToken) =>
        await db.CourseCategories.Where(item => item.Id == category.Id)
            .ExecuteUpdateAsync(set => set.SetProperty(item => item.Name, category.Name), cancellationToken) > 0;

    // the key of the trainings lets go of it by itself (ON DELETE SET NULL)
    public async Task<CourseCategory?> DeleteAsync(Guid categoryId, CancellationToken cancellationToken)
    {
        var asked = db.CourseCategories.Where(category => category.Id == categoryId);
        var name = await asked.Select(category => category.Name).SingleOrDefaultAsync(cancellationToken);
        return name is not null && await asked.ExecuteDeleteAsync(cancellationToken) > 0 ? new CourseCategory(categoryId, name) : null;
    }
}
