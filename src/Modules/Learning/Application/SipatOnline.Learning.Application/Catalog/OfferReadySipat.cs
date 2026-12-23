using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>Offers a model whole, as a ready SIPAT: what a company on Bronze picks its training from.</summary>
public sealed class OfferReadySipat(CatalogAccess access, ICourseReads courses, ICourseStore store) : IUseCase<OfferReadySipatCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(OfferReadySipatCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        if (await courses.FindAsync(command.CourseId, cancellationToken) is not { } course) return CatalogErrors.CourseNotFound;
        if (course.TenantId is not null) return CatalogErrors.OnlyAModelIsOffered;
        return await store.SetReadySipatAsync(command.CourseId, command.Ready, cancellationToken) ? Done.Success : CatalogErrors.CourseNotFound;
    }
}
