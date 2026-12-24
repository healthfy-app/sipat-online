namespace SipatOnline.Learning.Application.Dubs;

/// <summary>What the dubs report as they are made.</summary>
public interface IDubLog
{
    void Dubbed(Guid videoId, string language, int characters);

    void NotDubbed(Guid videoId, string language, Exception exception);

    /// <summary>The people of a video were told apart: how many.</summary>
    void PeopleHeard(Guid videoId, int people);

    /// <summary>They could not be: its dub has one voice.</summary>
    void PeopleNotTold(Guid videoId, Exception exception);
}
