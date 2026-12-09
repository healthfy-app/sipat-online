namespace SipatOnline.Tenancy.Application.Appearance;

/// <summary>Whether a picture is a PNG the portal takes as a company's logo: its signature, its size and its pixels.</summary>
public interface ILogoValidator
{
    bool IsValid(byte[] png);
}
