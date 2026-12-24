using SipatOnline.Learning.Application.Categories;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The categories of the library in memory.</summary>
internal sealed class FakeCategories(params CourseCategory[] kept) : ICategoryStore
{
    public List<CourseCategory> Kept { get; } = [.. kept];

    /// <summary>How many trainings are in each.</summary>
    public Dictionary<Guid, int> Counts { get; } = [];

    public Task<IReadOnlyList<CourseCategory>> ListAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<CourseCategory>>(Kept);

    public Task<IReadOnlyDictionary<Guid, int>> CourseCountsAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<Guid, int>>(Counts);

    public Task<bool> ExistsAsync(Guid categoryId, CancellationToken cancellationToken) => Task.FromResult(Kept.Exists(item => item.Id == categoryId));

    public Task<bool> HoldAsync(Guid categoryId, CancellationToken cancellationToken) => ExistsAsync(categoryId, cancellationToken);

    public Task<CourseCategory?> FindNamedAsync(string name, Guid? except, CancellationToken cancellationToken) =>
        Task.FromResult(Kept.Find(item => item.Id != except && string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase)));

    public Task AddAsync(CourseCategory category, DateTimeOffset at, CancellationToken cancellationToken)
    {
        Kept.Add(category);
        return Task.CompletedTask;
    }

    public Task<bool> RenameAsync(CourseCategory category, CancellationToken cancellationToken)
    {
        var at = Kept.FindIndex(item => item.Id == category.Id);
        if (at >= 0) Kept[at] = category;
        return Task.FromResult(at >= 0);
    }

    public Task<CourseCategory?> DeleteAsync(Guid categoryId, CancellationToken cancellationToken)
    {
        var category = Kept.Find(item => item.Id == categoryId);
        if (category is not null) Kept.Remove(category);
        return Task.FromResult(category);
    }
}
