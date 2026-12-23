using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Certificates;

/// <summary>
/// Saves the pictures of the company's certificates (the personalized certificate, Ouro and above): a cover across the top,
/// an emblem and a picture in the footer.
/// A new row every time: the certificates already issued keep the one they were issued with.
/// </summary>
public sealed class SaveCertificateTemplate(
    ICertificateTemplateStore store,
    ICertificateLogoStore logos,
    ICertificatePictures checker,
    ICompanyPlans plans,
    AuditedChange change,
    TimeProvider clock) : IUseCase<SaveCertificateTemplateCommand, CertificateTemplateView>
{
    public async Task<Result<CertificateTemplateView>> HandleAsync(SaveCertificateTemplateCommand command, CancellationToken cancellationToken)
    {
        if (!CompanyCapabilities.For(await plans.GetAsync(command.CompanyId, cancellationToken)).CustomCertificate)
            return CertificateTemplateErrors.NotInPlan;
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
            if (!read.IsSuccess) return read.Error;
            pictures[index] = read.Value.Picture;
        }

        if (!await store.ActiveAsync(command.CompanyId, cancellationToken)) return CertificateTemplateErrors.NotFound;
        var current = (await store.CurrentAsync(command.CompanyId, cancellationToken))?.Pictures;
        var chosen = new CertificateTemplate(
            Chosen(0, current?.Cover), Chosen(1, current?.Emblem), Chosen(2, current?.Footer));
        var next = chosen is { Cover: null, Emblem: null, Footer: null } ? null : new StoredCertificateTemplate(Guid.CreateVersion7(), chosen);

        await change.RunAsync(
            async token =>
            {
                await store.ReplaceAsync(command.CompanyId, next, clock.GetUtcNow(), token);
                return Done.Success;
            },
            _ => new AuditRecord(command.ActorId, new TenantId(command.CompanyId), "tenant.certificate_template.updated",
                "tenant", command.CompanyId.ToString("D"), clock.GetUtcNow()),
            cancellationToken);
        return Result<CertificateTemplateView>.Success(new CertificateTemplateView(next, await logos.SizeAsync(command.CompanyId, cancellationToken)));

        CertificateLogo? Chosen(int index, CertificateLogo? kept) =>
            pictures[index] ?? (sent[index].Picture.Remove ? null : kept);
    }

    private Result<ReadPicture> Read(SentPicture sent, int maximum, string name)
    {
        if (sent.Base64 is not { } base64) return Result<ReadPicture>.Success(new ReadPicture(null));
        if (sent.Remove) return CertificateTemplateErrors.Both(name);
        if (base64.Length > maximum * 4 / 3 + 4) return CertificateTemplateErrors.TooLarge(name, maximum);
        byte[] data;
        try { data = Convert.FromBase64String(base64); }
        catch (FormatException) { return CertificateTemplateErrors.NotAFile(name); }
        var check = checker.Check(data, maximum);
        return check.ContentType is { } contentType
            ? Result<ReadPicture>.Success(new ReadPicture(new CertificateLogo(data, contentType)))
            : CertificateTemplateErrors.Refused(name, check.Refusal);
    }
}
