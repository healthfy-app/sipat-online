using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Certificates.Templates;
using SipatOnline.Learning.Domain.Certificates;

namespace SipatOnline.Learning.Application.Certificates.Pictures;

/// <summary>Reads the pictures sent for a certificate template: each has to be one the PDF can draw, within the limit of its place.</summary>
public sealed class SentPictures(ICertificatePictures checker)
{
    public Result<TemplateChange> Read(SaveCertificateTemplateCommand sent)
    {
        var cover = Read(sent.Cover, CertificatePictureLimits.MaximumCoverBytes, CertificateWords.Cover);
        if (!cover.IsSuccess) return cover.Error;
        var emblem = Read(sent.Emblem, CertificatePictureLimits.MaximumSmallPictureBytes, CertificateWords.Emblem);
        if (!emblem.IsSuccess) return emblem.Error;
        var footer = Read(sent.Footer, CertificatePictureLimits.MaximumSmallPictureBytes, CertificateWords.Footer);
        return footer.Map(picture => new TemplateChange(cover.Value, emblem.Value, picture));
    }

    /// <param name="place">Its place, as the refusals say it: "A capa".</param>
    private Result<PictureChange> Read(SentPicture sent, int maximumBytes, string place)
    {
        if (sent.Base64 is not { } base64) return Result<PictureChange>.Success(new PictureChange(null, sent.Remove));
        if (sent.Remove) return CertificateTemplateErrors.Both(place);
        // four characters say three bytes: a text longer than that is not even read
        if (base64.Length > (maximumBytes * 4 / 3) + 4) return CertificateTemplateErrors.TooLarge(place, maximumBytes);
        byte[] data;
        try { data = Convert.FromBase64String(base64); }
        catch (FormatException) { return CertificateTemplateErrors.NotAFile(place); }
        var check = checker.Check(data, maximumBytes);
        return check.ContentType is { } contentType
            ? Result<PictureChange>.Success(new PictureChange(new CertificateLogo(data, contentType), false))
            : CertificateTemplateErrors.Refused(place, check.Refusal);
    }
}
