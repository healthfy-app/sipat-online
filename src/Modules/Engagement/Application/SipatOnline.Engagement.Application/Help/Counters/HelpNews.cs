namespace SipatOnline.Engagement.Application.Help.Counters;

/// <summary>What moves in the help for someone.</summary>
/// <param name="Waiting">Of what they answer, how many wait.</param>
/// <param name="Unread">Of what they asked, how many have an answer not read.</param>
/// <param name="Open">Of what they asked, how many are not over.</param>
public sealed record HelpNews(int Waiting, int Unread, int Open)
{
    public static HelpNews None { get; } = new(0, 0, 0);
}
