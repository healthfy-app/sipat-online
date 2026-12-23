using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Certificates;

namespace SipatOnline.Learning.Application.CompanyCertificates;

/// <summary>"Baixar todos": every certificate the page shows (the same place, training and search) in one .zip.</summary>
public sealed class DownloadCertificates(LearningActor actor, ICompanyReach companyReach, ICompanyCertificateQueries certificates,
    ICertificateDocuments documents) : IUseCase<CertificatesZipQuery, Stream>
{
    /// <summary>At most this many PDFs in one file.</summary>
    public const int Maximum = 2000;

    public async Task<Result<Stream>> HandleAsync(CertificatesZipQuery query, CancellationToken cancellationToken)
    {
        var company = actor.Company();
        if (!company.IsSuccess) return CertificateErrors.NotAllowed;
        var tenantId = company.Value.Value;
        // the scope is in this list: the file is made only of the certificates in it
        var reached = query.Filter with { Scope = (await companyReach.CurrentAsync(cancellationToken)).Narrow(query.Filter.Scope) };
        var entries = await certificates.ZipEntriesAsync(tenantId, reached, Maximum + 1, cancellationToken);
        if (entries.Count == 0) return CompanyCertificateErrors.NothingToDownload;
        if (entries.Count > Maximum) return CompanyCertificateErrors.TooManyToDownload(Maximum);
        return Result<Stream>.Success(await documents.ZipAsync(tenantId, entries, cancellationToken));
    }
}
