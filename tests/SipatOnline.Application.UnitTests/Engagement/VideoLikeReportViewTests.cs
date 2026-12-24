using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Engagement.Application.Comments.Likes;
using SipatOnline.Engagement.Domain.Comments.Likes;
using SipatOnline.Engagement.Domain.Text;
using SipatOnline.Learning.Contracts;

namespace SipatOnline.Application.UnitTests.Engagement;

/// <summary>The report of the likes, from what the database counted to what is shown.</summary>
public sealed class VideoLikeReportViewTests
{
    private static readonly DateOnly Today = new(2026, 12, 24);
    private static readonly DateTimeOffset Morning = new(2026, 12, 24, 11, 0, 0, TimeSpan.Zero);
    private static readonly (Guid First, Guid Second, Guid Gone) Company = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
    private static readonly Guid Ana = Guid.NewGuid();

    [Fact]
    public void A_period_is_whole_days_of_Brasilia_and_what_is_not_a_period_is_all_the_time()
    {
        var options = new CommentOptions();
        var week = VideoLikePeriod.Of(7, options.LikeReportLongestPeriod, options.LikeReportChartDays, Today);

        Assert.Equal(new DateTimeOffset(2026, 12, 18, 3, 0, 0, TimeSpan.Zero), week.Since);
        Assert.Equal(new DateTimeOffset(2026, 12, 11, 3, 0, 0, TimeSpan.Zero), week.Before);
        Assert.Equal((7, new DateOnly(2026, 12, 18), Today), (week.Chart.Count(), week.Chart.First(), week.Chart.Last()));
        foreach (var asked in new int?[] { null, 0, -5, 367 })
        {
            var always = VideoLikePeriod.Of(asked, options.LikeReportLongestPeriod, options.LikeReportChartDays, Today);
            Assert.Equal((null, null, 90), (always.Since, always.Before, always.Chart.Count()));
        }
    }

    [Fact]
    public void The_report_adds_up_the_companies_and_says_what_is_gone()
    {
        VideoLikeCount[] likes =
        [
            new("luvas", Company.First, Ever: 9, Likes: 2, Feedbacks: 1, Morning), new("luvas", Company.Second, Ever: 3, Likes: 3, Feedbacks: 0, Morning),
            new("botas", Company.Gone, Ever: 1, Likes: 1, Feedbacks: 0, Morning), new("antigo", Company.First, Ever: 4, Likes: 0, Feedbacks: 0, null)
        ];
        var names = new SpokenNames(new Dictionary<Guid, string> { [Company.First] = "Primeira", [Company.Second] = "Segunda" }, new Dictionary<Guid, string> { [Ana] = "Ana" });
        SaidComment[] top = [new(5, 4, "botas", Company.First, Ana, FromOperation: true, "Isso!", Morning, 2)];
        LikeFeedback[] feedback = [new("luvas", Company.Second, Guid.NewGuid(), "Gostei", Morning)];
        var figures = new VideoLikeFigures(likes, People: 5, LikesBefore: 8, new Dictionary<DateOnly, int> { [Today] = 6 }, [new("luvas", 3, 1), new("antigo", 1, 0)], 2, top, feedback, names);
        var view = new VideoLikeReportView(figures, new Dictionary<string, int> { ["luvas"] = 24, ["parado"] = 10 }, new CommentOptions());

        Assert.Equal(["luvas", "botas", "parado"], view.Videos);
        var report = view.Of(VideoLikePeriod.Of(2, longest: 366, chart: 90, Today), view.Videos.ToDictionary(video => video, video => new VideoCard(video == "botas" ? null : video, "Sipat", null, null)));

        Assert.Equal((6, 8, 2, 5, 4, 1, 2, 1), (report.Likes, report.PreviousLikes, report.Videos, report.People, report.Comments, report.Replies, report.CommentLikes, report.Feedbacks));
        Assert.Equal([0, 6], report.Days.Select(day => day.Likes));
        Assert.Equal([("Primeira", 13), ("Segunda", 3), ("Empresa removida", 1)], report.Companies.Select(company => (company.Name, company.Likes)));
        Assert.Equal([("luvas", 5, 24, 50, 3), ("Vídeo removido", 1, 1, 100, 0)], report.Rows.Select(row => (row.Title, row.Likes, row.Viewers, row.Rate, row.Comments)));
        Assert.Equal(["Segunda", "Primeira"], report.Rows[0].Companies.Select(company => company.Name));
        Assert.Equal(["parado", "luvas"], report.Attention.Select(item => item.Reference));
        // the list has a size; the number is of every video liked in the period
        var shorter = new VideoLikeReportView(figures, new Dictionary<string, int>(), new CommentOptions { LikeReportVideos = 1 })
            .Of(VideoLikePeriod.Of(2, longest: 366, chart: 90, Today), view.Videos.ToDictionary(video => video, video => new VideoCard(video, "Sipat", null, null)));
        Assert.Equal((2, 1), (shorter.Videos, shorter.Rows.Count));
        Assert.Equal((SpeakerNames.Operation, true), (report.TopComments[0].Author, report.TopComments[0].Answer));
        Assert.Equal(("Pessoa removida", "Segunda", "luvas"), (report.LatestFeedback[0].Author, report.LatestFeedback[0].Company, report.LatestFeedback[0].Video));
    }
}
