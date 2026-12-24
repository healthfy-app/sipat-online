using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Subjects;

/// <summary>Takes an assunto off the list and off every video and game it was on. The videos and games stay.</summary>
public sealed class DeleteSubject(CatalogAccess access, ISubjectStore subjects, AuditedChange changes) : IUseCase<DeleteSubjectCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(DeleteSubjectCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;

        var deleted = await changes.RunAsync(
            async token => await subjects.DeleteAsync(command.SubjectId, token) is { } subject
                ? Result<VideoSubject>.Success(subject)
                : SubjectErrors.NotFound,
            // its name is only here from now on
            subject => access.Line("learning.video_subject.deleted", "video_subject", subject.Id, subject.Name),
            cancellationToken);
        return deleted.AsDone();
    }
}
