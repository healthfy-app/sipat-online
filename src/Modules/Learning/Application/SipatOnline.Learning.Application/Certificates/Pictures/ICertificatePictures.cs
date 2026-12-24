namespace SipatOnline.Learning.Application.Certificates.Pictures;

/// <summary>Reads a picture the way the PDF will draw it.</summary>
public interface ICertificatePictures
{
    PictureCheck Check(byte[] data, int maximumBytes);

    /// <summary>Whether it is a PNG the certificate takes as a company's logo; one turned down is noted in the log.</summary>
    bool TakesLogo(Guid companyId, byte[] data, string? contentType);
}
