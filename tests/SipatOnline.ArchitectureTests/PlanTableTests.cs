using System.Text.RegularExpressions;
using SipatOnline.ArchitectureTests.Scoreboard;
using SipatOnline.BuildingBlocks.Application.Plans;

namespace SipatOnline.ArchitectureTests;

/// <summary>
/// Which plan has what is decided in the server (PlanFeatures). The portal puts a padlock where the server refuses and the
/// site sells it: a change in one place alone would lock what is allowed, or sell what is not.
/// </summary>
public sealed partial class PlanTableTests
{
    private static readonly Dictionary<string, PlanFeature> Locks = new()
    {
        ["grid"] = PlanFeature.Grid,
        ["stage"] = PlanFeature.Grid,
        ["cover"] = PlanFeature.Grid,
        ["audience"] = PlanFeature.Grid,
        ["duplicate"] = PlanFeature.Grid,
        ["branding"] = PlanFeature.Branding,
        ["certificate"] = PlanFeature.Certificate,
        ["games"] = PlanFeature.Games,
        ["ranking"] = PlanFeature.Games,
        ["videos"] = PlanFeature.Videos,
        ["comments"] = PlanFeature.Comments,
        ["chat"] = PlanFeature.Chat,
    };

    private static readonly Dictionary<string, PlanFeature> Sold = new()
    {
        ["ownWeek"] = PlanFeature.Grid,
        ["brand"] = PlanFeature.Branding,
        ["games"] = PlanFeature.Games,
        ["ownVideos"] = PlanFeature.Videos,
        ["chat"] = PlanFeature.Chat,
    };

    [Fact]
    public void The_portal_locks_what_the_server_refuses() =>
        AssertSame(Locks, Offer().Matches(RepositoryFiles.Read("src/Web/SipatOnline.Web/src/plans/offers.ts")));

    [Fact]
    public void The_site_sells_what_the_server_allows()
    {
        var plans = RepositoryFiles.Read("src/Site/src/plans.ts");
        var start = plans.IndexOf("export const planWith = {", StringComparison.Ordinal);

        AssertSame(Sold, Pair().Matches(plans[start..plans.IndexOf('}', start)]));
    }

    private static void AssertSame(Dictionary<string, PlanFeature> features, MatchCollection written) => Assert.Equal(
        features.Select(item => $"{item.Key}: {PlanFeatures.From(item.Value)}").Order(StringComparer.Ordinal),
        written.Select(item => $"{item.Groups["name"].Value}: {item.Groups["plan"].Value}").Order(StringComparer.Ordinal));

    /// <summary>A padlock of offers.ts and the first plan that opens it.</summary>
    [GeneratedRegex(@"^  (?<name>\w+): \{\n    from: '(?<plan>\w+)'", RegexOptions.Multiline)]
    private static partial Regex Offer();

    [GeneratedRegex(@"(?<name>\w+): '(?<plan>\w+)'")]
    private static partial Regex Pair();
}
