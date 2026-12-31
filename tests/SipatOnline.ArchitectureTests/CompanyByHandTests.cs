using System.Text.RegularExpressions;
using SipatOnline.ArchitectureTests.Scoreboard;

namespace SipatOnline.ArchitectureTests;

/// <summary>
/// Where the global company filter does not reach: the accounts, which are left out of it because a sign-in looks the person up
/// before the company is known, and the SQL written by hand. There whoever writes the query says the company, and these closed
/// lists hold the ones that do not say it in the text, each with what keeps it to its company. A new one is a new line here.
/// </summary>
public sealed partial class CompanyByHandTests
{
    /// <summary>File → how many of its queries read the accounts without naming a company (OfCompany, InScope) or the operation (OfThePlatform).</summary>
    private static readonly IReadOnlyDictionary<string, int> Accounts = new Dictionary<string, int>(StringComparer.Ordinal)
    {
        // a new account, which already says its company
        ["src/Infrastructure/SipatOnline.Infrastructure/Persistence/Identity/NewAccountRow.cs"] = 1,

        // the names of who is in rows already read inside the company (messages, comments, likes, requests, acts, exports,
        // coordinations, bad sessions, and the lists behind the numbers). One of the operation is in them too, and it has no
        // company: that is why none is asked
        ["src/Infrastructure/SipatOnline.Infrastructure/Persistence/Identity/PeopleOfRows.cs"] = 1,
        ["Engagement/Chat/ChatModerationReading.cs"] = 3, // two of names; the third, of the muted, meets ChatMutes, which has the filter
        ["Engagement/Chat/ChatPageReading.cs"] = 1,
        ["Engagement/Chat/EfChatArchive.cs"] = 1,
        ["Engagement/Chat/EfChatExportLog.cs"] = 1,
        ["Engagement/Comments/CommentAuthors.cs"] = 1,
        ["Engagement/Comments/CommentDeskFactsReading.cs"] = 1,
        ["Engagement/Comments/CommentDeskReading.cs"] = 2, // the search by the author's name, and the muted, as in the chat
        ["Engagement/Comments/EfVideoLikeFigures.cs"] = 1,
        ["Engagement/Help/EfHelpQueries.cs"] = 1, // the search by the name of who asked, in requests already of the scope
        ["Engagement/Help/HelpReading.cs"] = 2,
        ["Identity/Persistence/EfRegistryQueries.cs"] = 1,
        ["Identity/Queries/EfCompanyTeamQueries.cs"] = 1,
        ["Identity/Queries/EfParticipantProfileQueries.cs"] = 1,
        ["Learning/Quality/EfWorstPlaybackStore.cs"] = 1,

        // the account of who is asking, by the id of the session: its company is what the query answers
        ["Engagement/Chat/EfChatDirectory.cs"] = 2,
        ["Engagement/Comments/EfCommentDirectory.cs"] = 1,
        ["Engagement/Help/EfHelpDirectory.cs"] = 1,
        ["Identity/Persistence/EfAccountContacts.cs"] = 1,
        ["Identity/Persistence/EfProfileStore.cs"] = 1,
        ["Identity/Queries/EfPersonalDataQueries.cs"] = 1,
        ["Identity/Queries/EfProfileQueries.cs"] = 1,
        ["Identity/Queries/EfSessionQueries.cs"] = 1,
        // the account a signup became, by the id its request keeps; the request was found inside the company
        ["Identity/Persistence/EfSignupRequestQueries.cs"] = 1,

        // the operation's list of companies counts the people of each one; asked for one company, it is narrowed on the next line
        ["Identity/Platform/EfPlatformCompanyQueries.cs"] = 1,
        // what runs when the platform starts: every administrator, and the accounts of the settings, with the company compared by hand
        ["Identity/Seeds/AdministratorsTakeTrainingsSeed.cs"] = 1,
        ["Identity/Seeds/SeededAccounts.cs"] = 1,
        // the workers of the certificates go through every company, each person met by the row's own id or company
        ["Learning/Certificates/Archive/EfCertificatePlaces.cs"] = 1,
        ["Learning/Certificates/PendingCertificates.cs"] = 1,
    };

    /// <summary>File → how many commands or queries it writes by hand. The filter still holds over what <c>FromSql</c> brings, and over nothing else.</summary>
    private static readonly IReadOnlyDictionary<string, int> ByHand = new Dictionary<string, int>(StringComparer.Ordinal)
    {
        // a row held by its id, or a turn taken by a key, and nothing of it answered but that it is there: who asks checks whose it is
        ["src/Infrastructure/SipatOnline.Infrastructure/Persistence/Identity/CompanyLevels.cs"] = 1,
        ["Learning/Catalog/EfTrainingGrids.cs"] = 1,
        ["Learning/Catalog/GamesInUse.cs"] = 1,
        ["Learning/Certificates/EfCertificateTemplateStore.cs"] = 1,
        ["Learning/CompanyVideos/EfCompanyVideoAccounts.cs"] = 1,
        ["Learning/Distribution/DayTurn.cs"] = 2,
        ["Learning/Distribution/EfDayTracks.cs"] = 1,
        ["Learning/Draws/DrawTurn.cs"] = 1,
        ["Sipats/Adapters/TrainingRecords.cs"] = 1,
        ["Sipats/Persistence/EfSipatEventStore.cs"] = 1,
        ["Tenancy/Persistence/EfCompanySeats.cs"] = 1,
        ["Tenancy/Persistence/EfCompanySettingsStore.cs"] = 1,

        // a row held and brought by FromSql: the filter, and the scope of who asks, still hold over it
        ["Engagement/Comments/EfCommentStore.cs"] = 1,
        ["Engagement/Help/EfHelpRequestStore.cs"] = 1,
        ["Learning/Draws/EfDrawStore.cs"] = 1,
        ["Learning/Videos/EfVideoLibraryStore.cs"] = 1,

        // the session of a video is of a person and not of a company: the domain refuses it to anyone else (PlaybackGrant)
        ["Learning/Playback/EfPlaybackGrants.cs"] = 1,

        // a row written with its company in it, in one statement that waits for whoever writes the same
        ["Engagement/Chat/EfChatComplaints.cs"] = 1,
        ["Engagement/Chat/EfChatPosts.cs"] = 2, // and one held by FromSql
        ["Engagement/Chat/EfChatPresence.cs"] = 2,
        ["Engagement/Comments/EfCommentLikes.cs"] = 1,
        ["Engagement/Comments/EfCommentReports.cs"] = 1,
        ["Engagement/Comments/EfVideoLikeStore.cs"] = 1,
        ["Engagement/Mutes/EfMuteList.cs"] = 1,
        ["Identity/Persistence/EfUnitSectorStore.cs"] = 1,
        ["Learning/Activities/EfActivityStore.cs"] = 3,
        ["Learning/Certificates/EfCertificateStore.cs"] = 1,
        ["Learning/Distribution/MissingDays.cs"] = 1,
        ["Learning/Participation/EfLessonProgressStore.cs"] = 2, // and one held, with the company in the text

        // the company is compared in the text
        ["Identity/Persistence/EfParticipantRecordStore.cs"] = 1,
        ["Identity/Persistence/EfSignupDecisionStore.cs"] = 3,
        ["Identity/Persistence/PlacedSectorLinks.cs"] = 1,
        ["Learning/Quality/EfPlaybackQualityDashboardStore.cs"] = 1,
        ["Learning/Reports/EfParticipationReads.cs"] = 1,

        // tables of no company: keys, blocked words, the questions of the help, sign-in attempts, categories, the mails of the site
        ["src/Infrastructure/SipatOnline.Infrastructure/Security/DataProtectionKeySeed.cs"] = 1,
        ["Engagement/Chat/EfBlockedWordList.cs"] = 1,
        ["Engagement/Help/EfFaqStore.cs"] = 1,
        ["Identity/Persistence/EfLoginAttemptCounter.cs"] = 1,
        ["Learning/Categories/EfCategoryStore.cs"] = 2, // and the turn of the names
        ["Learning/Subjects/EfSubjectStore.cs"] = 1, // the turn of the names
        ["Tenancy/Mail/EfPasswordLinkMail.cs"] = 1,
        ["Tenancy/Mail/EfSiteMailOutbox.cs"] = 3,

        // work of the platform over every company: the queue of conversions and what expired
        ["Learning/Conversion/EfConversionJobs.cs"] = 1,
        ["Learning/Playback/PlaybackRetention.cs"] = 1,
    };

    [Fact]
    public void Only_the_listed_queries_read_the_accounts_without_saying_the_company() => Assert.Equal(Told(Accounts), Told(Counted(AccountsOfAnyone())));

    [Fact]
    public void Only_the_listed_files_write_their_own_sql() => Assert.Equal(Told(ByHand), Told(Counted(Sql())));

    [Theory]
    [InlineData("db.Users.Where(user => user.Id == id)")]
    [InlineData("dbContext.Users.AsNoTracking()\n            .Where(user => user.IsActive)")]
    [InlineData("from user in db.Users.AsNoTracking().Within(scope)")]
    [InlineData("db.Set<PlatformIdentityUser>().Single()")]
    public void An_account_read_without_the_company_is_seen(string code) => Assert.Matches(AccountsOfAnyone(), code);

    [Theory]
    [InlineData("db.Users.OfCompany(tenant).Where(user => user.IsActive)")]
    [InlineData("db.Users.AsNoTracking()\n            .OfCompany(tenant)")]
    [InlineData("db.Users.AsNoTracking().InScope(companies)")]
    [InlineData("dbContext.Users.OfThePlatform().Single()")]
    public void One_that_says_the_company_is_not(string code) => Assert.DoesNotMatch(AccountsOfAnyone(), code);

    private static Dictionary<string, int> Counted(Regex query) => RepositoryFiles.Source(".cs")
        .Select(path => (Path: path, Count: query.Count(Code(path)))).Where(file => file.Count > 0)
        .ToDictionary(file => InfrastructureOf().Replace(file.Path, "$1/"), file => file.Count, StringComparer.Ordinal);

    private static string Code(string path) => string.Join('\n', RepositoryFiles.Read(path).Split('\n').Where(line => !NotCode().IsMatch(line)));

    private static IEnumerable<string> Told(IReadOnlyDictionary<string, int> files) =>
        files.OrderBy(file => file.Key, StringComparer.Ordinal).Select(file => $"{file.Key}: {file.Value}");

    /// <summary>A place inside a scope (<c>Within</c>) is not a company: whoever reaches everyone reaches the ones of the others.</summary>
    [GeneratedRegex(@"(?:\.Users\b|\bSet<PlatformIdentityUser>\(\))(?!(?:\s*\.AsNoTracking\(\))?\s*\.(?:OfCompany|OfThePlatform|InScope)\()")]
    private static partial Regex AccountsOfAnyone();

    [GeneratedRegex(@"\.(?:FromSql|ExecuteSql|SqlQuery)\w*(?:<\w+>)?\(")]
    private static partial Regex Sql();

    [GeneratedRegex(@"^\s*(?:using |namespace |//)")]
    private static partial Regex NotCode();

    [GeneratedRegex(@"^src/Modules/(\w+)/Infrastructure/[^/]+/")]
    private static partial Regex InfrastructureOf();
}
