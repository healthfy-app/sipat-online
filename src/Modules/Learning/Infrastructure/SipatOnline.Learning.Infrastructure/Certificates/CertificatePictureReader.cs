using SipatOnline.Learning.Application.Certificates;

namespace SipatOnline.Learning.Infrastructure.Certificates;

/// <summary>Reads the picture with the PDF library, the one that will draw it.</summary>
public sealed class CertificatePictureReader : ICertificatePictures
{
    public PictureCheck Check(byte[] data, int maximumBytes) =>
        new(CertificateTemplates.DetectContentType(data, maximumBytes, out var refusal), refusal);
}
