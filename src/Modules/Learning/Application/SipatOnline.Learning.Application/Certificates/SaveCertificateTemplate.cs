using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Certificates;

/// <summary>
/// Saves the pictures of the company's certificates: a cover across the top, an emblem and a picture in the footer.
/// A new row every time: the certificates already issued keep the one they were issued with.
/// </summary>
public sealed class SaveCertificateTemplate(
    ICertificateTemplateStore store,
    ICertificateLogoStore logos,
    ICertificatePictures checker,
    IApplicationUnitOfWork unitOfWork,
    IAuditTrail audit,
    TimeProvider clock) : IUseCase<SaveCertificateTemplateCommand, CertificateTemplateView>
{
    public async Task<Result<CertificateTemplateView>> HandleAsync(SaveCertificateTemplateCommand command, CancellationToken cancellationToken)
    {
        var sent = new (SentPicture Picture, int Maximum, string Name)[]
        {
            (command.Cover, CertificatePictureLimits.MaximumCoverBytes, "A capa"),
            (command.Emblem, CertificatePictureLimits.MaximumSmallPictureBytes, "O emblema"),
            (command.Footer, CertificatePictureLimits.MaximumSmallPictureBytes, "A imagem do rodapé"),
        };
        var pictures = new CertificateLogo?[sent.Length];
        for (var index = 0; index < sent.Length; index++)
        {
            var read = Read(sent[index].Picture, sent[index].Maximum, sent[index].Name);
            if (!read.IsSuccess) return Result<CertificateTemplateView>.Failure(read.Error);
            pictures[index] = read.Value.Picture;
        }

        if (!await store.ActiveAsync(command.CompanyId, cancellationToken)) return Result<CertificateTemplateView>.Failure(CertificateTemplateErrors.NotFound);
        var current = (await store.CurrentAsync(command.CompanyId, cancellationToken))?.Pictures;
        var chosen = new CertificateTemplate(
            Chosen(0, current?.Cover), Chosen(1, current?.Emblem), Chosen(2, current?.Footer));
        var next = chosen is { Cover: null, Emblem: null, Footer: null } ? null : new StoredCertificateTemplate(Guid.CreateVersion7(), chosen);

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        store.Replace(command.CompanyId, next, clock.GetUtcNow());
        await audit.WriteAsync(new AuditRecord(command.ActorId, new TenantId(command.CompanyId), "tenant.certificate_template.updated",
            "tenant", command.CompanyId.ToString("D"), clock.GetUtcNow()), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<CertificateTemplateView>.Success(new CertificateTemplateView(next, await logos.SizeAsync(command.CompanyId, cancellationToken)));

        CertificateLogo? Chosen(int index, CertificateLogo? kept) =>
            pictures[index] ?? (sent[index].Picture.Remove ? null : kept);
    }

    private Result<ReadPicture> Read(SentPicture sent, int maximum, string name)
    {
        if (sent.Base64 is not { } base64) return Result<ReadPicture>.Success(new ReadPicture(null));
        if (sent.Remove) return Result<ReadPicture>.Failure(CertificateTemplateErrors.Both(name));
        if (base64.Length > maximum * 4 / 3 + 4) return Result<ReadPicture>.Failure(CertificateTemplateErrors.TooLarge(name, maximum));
        byte[] data;
        try { data = Convert.FromBase64String(base64); }
        catch (FormatException) { return Result<ReadPicture>.Failure(CertificateTemplateErrors.NotAFile(name)); }
        var check = checker.Check(data, maximum);
        return check.ContentType is { } contentType
            ? Result<ReadPicture>.Success(new ReadPicture(new CertificateLogo(data, contentType)))
            : Result<ReadPicture>.Failure(CertificateTemplateErrors.Refused(name, check.Refusal));
    }
}
