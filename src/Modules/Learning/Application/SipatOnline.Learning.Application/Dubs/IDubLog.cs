namespace SipatOnline.Learning.Application.Dubs;

/// <summary>What the dubs report as they are made.</summary>
public interface IDubLog
{
    void Dubbed(Guid videoId, string language, int characters);

    void NotDubbed(Guid videoId, string language, Exception exception);
}
