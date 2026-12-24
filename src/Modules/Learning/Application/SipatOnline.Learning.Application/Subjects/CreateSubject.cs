using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Subjects;

/// <summary>Puts an assunto on the list. A name already there, whatever its case, gives back that one instead of a twin.</summary>
public sealed class CreateSubject(CatalogAccess access, ISubjectStore subjects, AuditedChange changes) : IUseCase<CreateSubjectCommand, KeptSubject>
{
    public async Task<Result<KeptSubject>> HandleAsync(CreateSubjectCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        var name = SubjectName.Of(command.Name);
        if (name.Length == 0) return SubjectErrors.NameRequired;
        if (name.Length > SubjectName.MaximumLength) return SubjectErrors.NameTooLong;

        if (await subjects.FindNamedAsync(name, cancellationToken) is { } listed)
            return Result<KeptSubject>.Success(new KeptSubject(listed, IsNew: false));
        var subject = new VideoSubject(Guid.NewGuid(), name);
        return await changes.RunAsync(
            async token =>
            {
                await subjects.AddAsync(subject, token);
                return Result<KeptSubject>.Success(new KeptSubject(subject, IsNew: true));
            },
            _ => access.Line("learning.video_subject.created", "video_subject", subject.Id),
            cancellationToken);
    }
}
