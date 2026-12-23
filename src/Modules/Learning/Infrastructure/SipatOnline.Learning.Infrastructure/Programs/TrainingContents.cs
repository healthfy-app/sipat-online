using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Contracts;

namespace SipatOnline.Learning.Infrastructure.Programs;

/// <summary>The content of each training is a course of the company: its days (Títulos), videos and cover live there.</summary>
public sealed class TrainingContents(PlatformDbContext db) : ITrainingContents
{
    public Guid Open(Guid companyId, string title, DateTimeOffset createdAt)
    {
        var content = new PlatformCourseEntity { Id = Guid.NewGuid(), Title = title, CreatedAt = createdAt, TenantId = companyId };
        db.PlatformCourses.Add(content);
        return content.Id;
    }

    public async Task RenameAsync(Guid contentId, string title, CancellationToken cancellationToken)
    {
        if (await db.PlatformCourses.SingleOrDefaultAsync(course => course.Id == contentId, cancellationToken) is { } content) content.Title = title;
    }
}
