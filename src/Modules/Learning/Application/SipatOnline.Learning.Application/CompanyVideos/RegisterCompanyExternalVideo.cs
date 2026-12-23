using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.CompanyVideos;

/// <summary>
/// A YouTube or Vimeo video by its link: no file and no room taken, so no plan or terms to ask; it is the company's own,
/// like what it sends. A link someone else had registered comes back as theirs, and is refused.
/// </summary>
public sealed class RegisterCompanyExternalVideo(
    ITenantContext tenant, CatalogAccessGrant grant, IUseCase<RegisterExternalVideoCommand, PlatformCourseVideo> register)
    : IUseCase<RegisterCompanyExternalVideoCommand, PlatformCourseVideo>
{
    public async Task<Result<PlatformCourseVideo>> HandleAsync(RegisterCompanyExternalVideoCommand command, CancellationToken cancellationToken)
    {
        if (tenant.CurrentTenantId is not { IsEmpty: false } company) return LearningErrors.CompanyRequired;
        grant.Grant(CatalogPermission.SendVideos, company.Value);
        var registered = await register.HandleAsync(
            new RegisterExternalVideoCommand(command.Provider, command.Url, command.Title, command.DurationMilliseconds, company.Value), cancellationToken);
        return registered.IsSuccess && registered.Value.OwnerTenantId != company.Value ? CompanyVideoErrors.LinkTaken : registered;
    }
}
