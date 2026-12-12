using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Profile;

/// <summary>The same as <see cref="GetPersonalData"/>, as a document to read and print: made for the download and kept nowhere.</summary>
public sealed class GetPersonalDataDocument(PersonalDataExport export, IPersonalDataDocument document)
    : IUseCase<GetPersonalDataDocumentQuery, byte[]>
{
    public async Task<Result<byte[]>> HandleAsync(GetPersonalDataDocumentQuery query, CancellationToken cancellationToken)
    {
        var data = await export.ReadAsync(cancellationToken);
        return data.IsSuccess ? Result<byte[]>.Success(document.Render(data.Value)) : Result<byte[]>.Failure(data.Error);
    }
}
