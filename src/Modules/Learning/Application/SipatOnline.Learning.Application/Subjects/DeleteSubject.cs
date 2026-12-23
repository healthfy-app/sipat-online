using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Subjects;

/// <summary>Takes an assunto off the list and off every video and game it was on. The videos and games stay.</summary>
public sealed class DeleteSubject(CatalogAccess access, ISubjectStore subjects) : IUseCase<DeleteSubjectCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(DeleteSubjectCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        return await subjects.DeleteAsync(command.SubjectId, cancellationToken) ? Done.Success : SubjectErrors.NotFound;
    }
}
