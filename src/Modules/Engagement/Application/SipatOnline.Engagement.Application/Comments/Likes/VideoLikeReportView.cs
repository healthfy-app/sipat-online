using SipatOnline.Engagement.Application.Comments.Moderation;
using SipatOnline.Engagement.Domain.Comments.Likes;
using SipatOnline.Learning.Contracts;

namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>The report of the likes made of what was counted: which videos it shows, in what order, and in what words.</summary>
public sealed class VideoLikeReportView
{
    private readonly VideoLikeFigures figures;
    private readonly IReadOnlyDictionary<string, int> watched;
    private readonly CommentOptions options;
    private readonly Dictionary<string, int> liked;
    private readonly int videos;
    private readonly LikedVideo[] most;
    private readonly (string Reference, int Viewers, int Rate)[] attention;

    /// <param name="watched">How many people watched each video, all the time.</param>
    public VideoLikeReportView(VideoLikeFigures figures, IReadOnlyDictionary<string, int> watched, CommentOptions options)
    {
        (this.figures, this.watched, this.options) = (figures, watched, options);
        liked = figures.Likes.GroupBy(count => count.Video).ToDictionary(video => video.Key, video => video.Sum(count => count.Ever));
        var inPeriod = figures.Likes.Where(count => count.Likes > 0).GroupBy(count => count.Video).Select(LikedVideo.Of).ToArray();
        videos = inPeriod.Length;
        most = inPeriod.OrderByDescending(video => video.Likes).ThenByDescending(video => video.LastLikedAt).Take(options.LikeReportVideos).ToArray();
        attention = VideoLikeRates.Attention(watched, liked);
    }

    /// <summary>The videos it shows anywhere: how each looks is asked for before it is made.</summary>
    public IReadOnlyCollection<string> Videos => most.Select(video => video.Video).Concat(attention.Select(item => item.Reference))
        .Concat(figures.TopComments.Select(comment => comment.Video)).Concat(figures.LatestFeedback.Select(words => words.Video)).Distinct().ToArray();

    public VideoLikeReport Of(VideoLikePeriod period, IReadOnlyDictionary<string, VideoCard> cards)
    {
        var names = figures.Names;
        string Title(string video) => cards.GetValueOrDefault(video)?.Title ?? CommentDeskWords.VideoGone;
        return new VideoLikeReport(
            Likes: figures.Likes.Sum(count => count.Likes),
            PreviousLikes: period.Days is null ? null : figures.LikesBefore,
            Videos: videos,
            People: figures.People,
            Comments: figures.Talk.Sum(video => video.Comments),
            Replies: figures.Talk.Sum(video => video.Answers),
            CommentLikes: figures.CommentLikes,
            Feedbacks: figures.Likes.Sum(count => count.Feedbacks),
            Rate: VideoLikeRates.Overall(watched, liked),
            Days: period.Chart.Select(day => new VideoLikeDay(day, figures.Days.GetValueOrDefault(day))).ToArray(),
            Companies: figures.Likes.GroupBy(count => count.CompanyId).Select(company => new VideoLikeCompany(company.Key, names.Company(company.Key), company.Sum(count => count.Ever)))
                .OrderByDescending(company => company.Likes).ThenBy(company => company.Name).ToArray(),
            Rows: Rows(cards, Title),
            Attention: attention.Select(item => new VideoLikeAttention(item.Reference, Title(item.Reference), cards[item.Reference].Picture, cards[item.Reference].Frame,
                item.Viewers, liked.GetValueOrDefault(item.Reference), item.Rate)).ToArray(),
            LatestFeedback: figures.LatestFeedback.Select(words => new VideoLikeWords(names.Person(words.PersonId), names.Company(words.CompanyId), words.Body, words.At, Title(words.Video))).ToArray(),
            TopComments: figures.TopComments.Select(comment => new VideoLikeTopComment(comment.Id, names.Person(comment.AuthorId, comment.FromOperation), names.Company(comment.CompanyId),
                comment.Body, comment.SentAt, comment.Likes, comment.ParentId is not null, Title(comment.Video), cards[comment.Video].Picture, cards[comment.Video].Frame)).ToArray());
    }

    private VideoLikeRow[] Rows(IReadOnlyDictionary<string, VideoCard> cards, Func<string, string> title)
    {
        var comments = figures.Talk.ToDictionary(video => video.Video, video => video.Comments);
        return most.Select(video => new VideoLikeRow(video.Video, title(video.Video), cards[video.Video].Picture, cards[video.Video].Frame, cards[video.Video].Provider, video.Likes,
            VideoLikeRates.Viewers(video.Video, watched, liked), VideoLikeRates.RateOf(video.Video, watched, liked), comments.GetValueOrDefault(video.Video), video.Feedbacks, video.LastLikedAt,
            video.Companies.Select(company => new VideoLikeCompany(company.CompanyId, figures.Names.Company(company.CompanyId), company.Likes))
                .OrderByDescending(company => company.Likes).ThenBy(company => company.Name).Take(options.LikeReportCompanies).ToArray())).ToArray();
    }
}
