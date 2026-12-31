using System.Text.RegularExpressions;
using SipatOnline.ArchitectureTests.Scoreboard;

namespace SipatOnline.ArchitectureTests;

/// <summary>
/// The global company filter is turned off only by AcrossCompanies(), and only in this closed list: the queries that read
/// the other companies' rows on purpose. A new one is a new line here, at the reviewer's sight.
/// </summary>
public sealed class CompanyFilterExceptionsTests
{
    private const string Infrastructure = "src/Infrastructure/SipatOnline.Infrastructure/";

    private static readonly Regex Across = new(@"\.AcrossCompanies\(\)");

    private static readonly Regex Ignore = new(@"\bIgnoreQueryFilters\(");

    /// <summary>File → how many of its queries read every company.</summary>
    private static readonly IReadOnlyDictionary<string, int> Listed = new Dictionary<string, int>(StringComparer.Ordinal)
    {
        // what is private to the other companies (their assuntos and videos), so that it stays hidden from this one
        ["src/Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/PlanSubjects/EfPlanSubjectStore.cs"] = 1,
        ["src/Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/CompanyVideos/EfPrivateVideos.cs"] = 2,
        // a game of another company is refused
        ["src/Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/Games/EfGameReads.cs"] = 1,
        // a signup key is unique on the whole platform
        ["src/Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Persistence/EfSignupLinkStore.cs"] = 1,
        // a quality report sent with another company's session id is refused, not taken as a new session
        ["src/Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/Quality/EfPlaybackQualityStore.cs"] = 1,
        // a YouTube or Vimeo link is unique on the whole platform: one another company registered is found to be refused (409);
        // and a deleted video is no longer of any company
        ["src/Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/Videos/EfVideoLibraryStore.cs"] = 2,
        // the operation's game library counts every company, in one cache entry
        ["src/Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/GameMetrics/EfGameMetricsReads.cs"] = 1,
        // and who they are, when it asks
        ["src/Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/GameMetrics/EfGamePlayers.cs"] = 1,
        // the trainings that are out, for the pages of a partner, kept to the companies they are asked for
        ["src/Modules/Sipats/Infrastructure/SipatOnline.Sipats.Infrastructure/Adapters/PublishedTrainings.cs"] = 1,
        // the pages of a partner read who received and finished the trainings of its companies, kept to their ids
        ["src/Modules/Tenancy/Infrastructure/SipatOnline.Tenancy.Infrastructure/Persistence/EfPartnerReports.cs"] = 2,
        // the names of the units of the people of many companies, for the same pages: only the units those people are in
        ["src/Modules/Identity/Infrastructure/SipatOnline.Identity.Infrastructure/Persistence/EfCompanyPeople.cs"] = 1,
        // how the videos look and who watched them, for the pages of many companies, kept to the companies they are asked for
        ["src/Modules/Learning/Infrastructure/SipatOnline.Learning.Infrastructure/Videos/VideoCards.cs"] = 2,
        // the likes, comments and chat of many companies (every one for the operation, a partner's for the partner), kept to the
        // companies of who asks (ICompanyAudience) query by query
        ["src/Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Comments/EfVideoLikeFigures.cs"] = 2,
        // and, by name, who is behind each number of the likes
        ["src/Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Comments/EfVideoLikeLists.cs"] = 5,
        ["src/Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Comments/CompanyCommentsReport.cs"] = 1,
        ["src/Modules/Engagement/Infrastructure/SipatOnline.Engagement.Infrastructure/Chat/EfChatSwitches.cs"] = 1,
    };

    [Fact]
    public void Only_the_listed_queries_read_every_company()
    {
        var found = RepositoryFiles.Source(".cs")
            .Select(path => (Path: path, Count: Across.Count(RepositoryFiles.Read(path))))
            .Where(item => item.Count > 0)
            .ToDictionary(item => item.Path, item => item.Count, StringComparer.Ordinal);

        Assert.Equal(
            Listed.OrderBy(item => item.Key, StringComparer.Ordinal),
            found.OrderBy(item => item.Key, StringComparer.Ordinal));
    }

    [Fact]
    public void Query_filters_are_turned_off_only_through_AcrossCompanies() =>
        Assert.Equal(
            new[] { Infrastructure + "Persistence/CompanyFilter.cs" },
            RepositoryFiles.Source(".cs").Where(path => Ignore.IsMatch(RepositoryFiles.Read(path))));
}
