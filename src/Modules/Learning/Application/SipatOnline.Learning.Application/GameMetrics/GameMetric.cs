namespace SipatOnline.Learning.Application.GameMetrics;

/// <summary>How a game went for the company: who played, how well, whether they liked it, and each of its questions.</summary>
public sealed record GameMetric(Guid Id, string Title, string GameType, bool CountsForRanking, int Players, double AverageStars,
    int AveragePoints, int Likes, int Dislikes, IReadOnlyList<QuestionMetric> Questions)
{
    public static GameMetric Of(PlayedGame played)
    {
        var game = played.Game;
        return new GameMetric(game.Id, game.Title, game.GameType.ToString(), game.CountsForRanking, played.Players,
            Math.Round(played.Stars, 1), (int)Math.Round(played.Points), played.Likes, played.Dislikes,
            [.. game.Asks().Select((question, index) => QuestionMetric.Of(index, question, played.Answers))]);
    }
}
