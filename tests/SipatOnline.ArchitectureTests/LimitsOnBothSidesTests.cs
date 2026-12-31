using System.Globalization;
using System.Text.RegularExpressions;
using SipatOnline.ArchitectureTests.Scoreboard;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Chat;
using SipatOnline.Engagement.Domain.Comments;
using SipatOnline.Engagement.Domain.Help;
using SipatOnline.Identity.Application.Import;
using SipatOnline.Identity.Application.Signup;
using SipatOnline.Identity.Application.Signup.Desk;
using SipatOnline.Identity.Domain.Registry;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Domain.Signup.Roster;
using SipatOnline.Identity.Domain.Users;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Certificates;
using SipatOnline.Learning.Domain.Draws;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;
using SipatOnline.Learning.Domain.Ranking;
using SipatOnline.Sipats.Domain.Sipats;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Partners;
using SipatOnline.Tenancy.Domain.Appearance;
using SipatOnline.Tenancy.Domain.Contacts;
using SipatOnline.Tenancy.Domain.Finance;
using SipatOnline.Tenancy.Domain.Letters;
using SipatOnline.Tenancy.Domain.Market;
using SipatOnline.Tenancy.Domain.Payments;
using SipatOnline.Tenancy.Domain.Quotes;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.ArchitectureTests;

/// <summary>
/// The portal and the site say a limit before the trip: the field stops there, a file too big is refused on the spot. The
/// server is who refuses. A number changed on one side alone would let the person write what the server does not take, or
/// refuse what it does.
/// </summary>
public sealed partial class LimitsOnBothSidesTests
{
    private static readonly Dictionary<string, decimal> Portal = new()
    {
        ["personName"] = DisplayName.MaximumLength,
        ["login"] = LoginIdentifier.MaximumLength,
        ["registration"] = ProfileText.MaximumRegistrationLength,
        ["email"] = ProfileText.MaximumEmailLength,
        ["shortestPassword"] = PasswordLength.Minimum,
        ["longestPassword"] = PasswordLength.Maximum,
        ["placeName"] = RegistryName.MaximumLength,
        ["importRows"] = ImportParticipants.MaximumRows,
        ["signupLinkName"] = SignupLinkLimits.MaximumNameLength,
        ["rosterLines"] = SignupRosterErrors.MaximumLines,
        ["linkPlaces"] = new SignupLimitOptions().PlacesOfLink,
        ["linkDays"] = SignupLinkLimits.LongestLifeDays,
        ["signupDecisions"] = SignupDeskErrors.MaximumDecisions,
        ["shortestKey"] = SignupKey.MinimumLength,
        ["longestKey"] = SignupKey.MaximumLength,

        ["companyName"] = TenantName.MaximumLength,
        ["companyKey"] = TenantKey.MaximumLength,
        ["accessDays"] = CompanyAccess.Days,
        ["accessReason"] = ChangeCompanyAccess.ReasonMaxLength,
        ["companyPeople"] = CompanyPeopleLimit.Maximum,
        ["contact"] = PlaceText.ContactLength,
        ["address"] = PlaceText.AddressLength,
        ["logoBytes"] = TenantImageLimits.LogoMaximumBytes,
        ["bannerBytes"] = TenantImageLimits.BannerMaximumBytes,
        ["fewestVideoGigabytes"] = CompanyVideoQuota.MinimumGigabytes,
        ["mostVideoGigabytes"] = CompanyVideoQuota.MaximumGigabytes,
        ["standardVideoGigabytes"] = (decimal)CompanyVideoQuota.InGigabytes(CompanyVideoQuota.StandardBytes),

        ["saleValue"] = DirectSaleRules.MaximumValue,
        ["salePeople"] = DirectSaleRules.MaximumPeople,
        ["saleNote"] = DirectSaleLengths.Note,
        ["boletoDays"] = PaymentWays.MostDays,
        ["letterEmail"] = CompanyLetterLengths.To,
        ["letterSubject"] = CompanyLetterLengths.Subject,
        ["letterText"] = CompanyLetterLengths.Text,
        ["marketName"] = MarketCompanyLengths.Name,
        ["marketContact"] = MarketCompanyLengths.Contact,
        ["marketSource"] = MarketCompanyLengths.Source,
        ["marketSourceUrl"] = MarketCompanyLengths.SourceUrl,
        ["marketNote"] = MarketCompanyLengths.Note,

        ["trainingTitle"] = SipatEventTitle.MaximumLength,
        ["trainingDescription"] = SipatEvent.MaximumDescriptionLength,
        ["categoryName"] = CategoryName.MaximumLength,
        ["videoTitle"] = VideoTitle.MaximumLength,
        ["videoBytes"] = VideoUploadRules.MaximumSizeBytes,
        ["coverBytes"] = CoverImageRules.MaximumSizeBytes,
        ["days"] = ProgramLimits.MaximumDays,
        ["dayTitle"] = ProgramLimits.MaximumDayTitleLength,
        ["dayVideos"] = ProgramLimits.MaximumVideosPerDay,
        ["dayGames"] = ProgramLimits.MaximumGamesPerDay,
        ["completionPercent"] = new LearningProgressOptions().CompletionThresholdPercent,
        ["certificateCoverBytes"] = CertificatePictureLimits.MaximumCoverBytes,
        ["certificatePictureBytes"] = CertificatePictureLimits.MaximumSmallPictureBytes,

        ["gameTitle"] = GameLimits.MaximumTitleLength,
        ["gameQuestions"] = GameLimits.MaximumQuestions,
        ["gameQuestion"] = GameLimits.MaximumQuestionLength,
        ["gameText"] = GameLimits.MaximumTextLength,
        ["gameReason"] = GameLimits.MaximumReasonLength,
        ["gameImageAddress"] = GameLimits.MaximumImageAddressLength,
        ["gameRisks"] = GameLimits.MaximumRisks,
        ["fewestPieces"] = GameLimits.MinimumPieces,
        ["mostPieces"] = GameLimits.MaximumPieces,
        ["fewestCards"] = GameLimits.MinimumCards,
        ["mostCards"] = GameLimits.MaximumCards,
        ["shortText"] = GameLimits.MaximumShortLength,
        ["fewestGroups"] = GameLimits.MinimumGroups,
        ["mostGroups"] = GameLimits.MaximumGroups,
        ["groupCards"] = GameLimits.MaximumGroupCards,
        ["dealtCards"] = GameLimits.DealtCards,
        ["fewestLetters"] = GameLimits.MinimumLetters,
        ["mostLetters"] = GameLimits.MaximumLetters,
        ["hiddenWords"] = GameLimits.HiddenWords,
        ["guessedWords"] = GameLimits.GuessedWords,
        ["drawName"] = DrawNames.MaximumLength,
        ["prizes"] = DrawPrizes.Maximum,
        ["prizeName"] = DrawNames.MaximumPrizeLength,
        ["rankingPrize"] = RankingSettings.MaximumPrizeLength,

        ["chatMessage"] = ChatLimits.MaximumLength,
        ["helpMessage"] = HelpLimits.MaximumLength,
        ["helpQuestion"] = HelpLimits.QuestionLength,
        ["helpAnswer"] = HelpLimits.AnswerLength,
        ["comment"] = CommentLimits.MaximumLength,
        ["exportRequester"] = ChatLimits.RequesterMaximum,
        ["exportReason"] = ChatLimits.ExportReasonMaximum,
        ["helpPage"] = HelpLimits.PageSize,
        ["replyPage"] = CommentLimits.ReplyPageSize,

        ["page"] = PageRequest.MaximumLimit,
    };

    private static readonly Dictionary<string, decimal> Site = new()
    {
        ["name"] = ContactRules.NameLength,
        ["email"] = ContactRules.EmailLength,
        ["companyName"] = TenantName.MaximumLength,
        ["quoteCompany"] = QuoteRequestRules.CompanyLength,
        ["quotePeople"] = QuoteRequestRules.MaxPeople,
        ["shortestPassword"] = ApplyAsPartner.PasswordLength,
        ["longestPassword"] = PasswordLength.Maximum,
    };

    [Fact]
    public void The_portal_stops_where_the_server_does() => AssertSame(Portal, "src/Web/SipatOnline.Web/src/lib/limits.ts");

    [Fact]
    public void The_site_stops_where_the_server_does() => AssertSame(Site, "src/Site/src/lib/limits.ts");

    private static void AssertSame(Dictionary<string, decimal> server, string file) => Assert.Equal(
        server.Select(limit => string.Create(CultureInfo.InvariantCulture, $"{limit.Key}: {limit.Value}")).Order(StringComparer.Ordinal),
        Limit().Matches(RepositoryFiles.Read(file))
            .Select(limit => string.Create(CultureInfo.InvariantCulture, $"{limit.Groups["name"].Value}: {Number(limit.Groups["number"].Value)}"))
            .Order(StringComparer.Ordinal));

    /// <summary>What a number written as "2 * 1024 * 1_024" is.</summary>
    private static decimal Number(string written) => written.Split('*')
        .Aggregate(1m, (product, factor) => product * decimal.Parse(factor.Replace("_", "", StringComparison.Ordinal), CultureInfo.InvariantCulture));

    [GeneratedRegex(@"^  (?<name>\w+): (?<number>[\d_.* ]+),\r?$", RegexOptions.Multiline)]
    private static partial Regex Limit();
}
