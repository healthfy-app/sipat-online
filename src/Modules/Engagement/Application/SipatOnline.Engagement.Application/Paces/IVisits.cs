namespace SipatOnline.Engagement.Application.Paces;

/// <summary>Who reads what others said to each other leaves a line in the history once in a while, not at every reading.</summary>
public interface IVisits
{
    /// <summary>True only for the first time a visit of this name is made within <paramref name="kept"/>.</summary>
    bool IsFirst(string visit, TimeSpan kept);
}
