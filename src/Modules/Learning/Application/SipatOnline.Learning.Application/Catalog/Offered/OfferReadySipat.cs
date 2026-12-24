using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Catalog.Offered;

/// <summary>Offers a model whole, as a ready SIPAT: what a company on Bronze picks its training from.</summary>
public sealed class OfferReadySipat(CatalogAccess access, ICourseReads courses, ICourseStore store, AuditedChange changes)
    : IUseCase<OfferReadySipatCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(OfferReadySipatCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        if (await courses.FindAsync(command.CourseId, cancellationToken) is not { } course) return CatalogErrors.CourseNotFound;
        if (!course.IsOfTheOperation) return CatalogErrors.OnlyAModelIsOffered;
        return await changes.RunAsync(
            async token => await store.SetReadySipatAsync(command.CourseId, command.Ready, token) ? Done.Success : CatalogErrors.CourseNotFound,
            _ => access.Line(
                command.Ready ? "learning.platform_course.ready_sipat_on" : "learning.platform_course.ready_sipat_off", "platform_course", command.CourseId),
            cancellationToken);
    }
}
