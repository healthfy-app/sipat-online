using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Videos.Uploads;

namespace SipatOnline.Learning.Application.CompanyVideos.Uploads;

/// <summary>The parts already sent of an upload the company opened, to resume it.</summary>
public sealed class ListCompanyUploadParts(CompanyVideoSending sending, IUseCase<ListUploadPartsQuery, IReadOnlyList<StoredUploadPart>> list)
    : IUseCase<ListCompanyUploadPartsQuery, IReadOnlyList<StoredUploadPart>>
{
    public Task<Result<IReadOnlyList<StoredUploadPart>>> HandleAsync(ListCompanyUploadPartsQuery query, CancellationToken cancellationToken) =>
        sending.ContinueAsync(query.VideoId, cancellationToken).Then(company => list.HandleAsync(
            new ListUploadPartsQuery(query.VideoId, query.UploadId, company.Value), cancellationToken));
}
