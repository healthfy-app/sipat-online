using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>Starts a training of the operation's: a draft with nothing in it yet.</summary>
public sealed class CreateCourse(CatalogAccess access, ICourseStore store, AuditedChange changes) : IUseCase<CreateCourseCommand, PlatformCourse>
{
    public async Task<Result<PlatformCourse>> HandleAsync(CreateCourseCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        var text = CourseText.Clean(command.Title, command.Description);
        if (!text.IsSuccess) return text.Error;
        if (string.IsNullOrWhiteSpace(access.UserId)) return CatalogErrors.ActorRequired;

        var course = new PlatformCourse(
            Guid.NewGuid(), text.Value.Title, text.Value.Description, access.Now, PlatformCourseStatus.Draft, command.GamificationEnabled, [], []);
        return await changes.RunAsync(
            async token =>
            {
                await store.AddAsync(course, token);
                return Result<PlatformCourse>.Success(course);
            },
            _ => access.Line("learning.platform_course.created", "platform_course", course.Id),
            cancellationToken);
    }
}
