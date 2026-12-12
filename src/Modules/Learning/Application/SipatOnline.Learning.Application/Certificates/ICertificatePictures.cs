namespace SipatOnline.Learning.Application.Certificates;

/// <summary>Reads a picture the way the PDF will draw it.</summary>
public interface ICertificatePictures
{
    PictureCheck Check(byte[] data, int maximumBytes);
}
