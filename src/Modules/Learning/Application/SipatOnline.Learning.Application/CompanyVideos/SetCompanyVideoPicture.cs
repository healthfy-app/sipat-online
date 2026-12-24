using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Videos.Pictures;

namespace SipatOnline.Learning.Application.CompanyVideos;

/// <summary>The picture of one of the company's own videos.</summary>
public sealed class SetCompanyVideoPicture(ITenantContext tenant, IUseCase<SetVideoPictureCommand, DateTimeOffset> set)
    : IUseCase<SetCompanyVideoPictureCommand, DateTimeOffset>
{
    public Task<Result<DateTimeOffset>> HandleAsync(SetCompanyVideoPictureCommand command, CancellationToken cancellationToken) =>
        tenant.Company().BindAsync(company => set.HandleAsync(new SetVideoPictureCommand(command.VideoId, command.Data, company.Value), cancellationToken));
}
