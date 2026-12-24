using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Videos.Uploads;

namespace SipatOnline.Learning.Application.CompanyVideos.Uploads;

/// <summary>The links for the next parts of an upload the company opened.</summary>
public sealed class SignCompanyUploadParts(CompanyVideoSending sending, IUseCase<SignUploadPartsCommand, IReadOnlyList<SignedUploadPart>> sign)
    : IUseCase<SignCompanyUploadPartsCommand, IReadOnlyList<SignedUploadPart>>
{
    public Task<Result<IReadOnlyList<SignedUploadPart>>> HandleAsync(SignCompanyUploadPartsCommand command, CancellationToken cancellationToken) =>
        sending.ContinueAsync(command.VideoId, cancellationToken).Then(company => sign.HandleAsync(
            new SignUploadPartsCommand(command.VideoId, command.UploadId, command.PartNumbers, company.Value), cancellationToken));
}
