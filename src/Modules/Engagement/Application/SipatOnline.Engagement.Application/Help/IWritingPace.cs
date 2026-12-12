namespace SipatOnline.Engagement.Application.Help;

/// <summary>How fast one person may write, in the chat and in the help together.</summary>
public interface IWritingPace
{
    /// <summary>False when the person wrote too much in a short time. A true counts as one more message written.</summary>
    bool MayWrite(Guid user);
}
