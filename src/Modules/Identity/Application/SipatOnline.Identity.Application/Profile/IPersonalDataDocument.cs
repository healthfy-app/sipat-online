namespace SipatOnline.Identity.Application.Profile;

/// <summary>The personal data as a document to read and print: made for the download and kept nowhere.</summary>
public interface IPersonalDataDocument
{
    byte[] Render(PersonalData data);
}
