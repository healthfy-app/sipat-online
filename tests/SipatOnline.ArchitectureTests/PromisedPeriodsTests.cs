using SipatOnline.ArchitectureTests.Scoreboard;
using SipatOnline.Engagement.Domain.Chat;
using SipatOnline.Engagement.Domain.Help;
using SipatOnline.Identity.Infrastructure.Signup;

namespace SipatOnline.ArchitectureTests;

/// <summary>How long we keep what a person writes is a promise the pages make: the number of the code is the one they say.</summary>
public sealed class PromisedPeriodsTests
{
    private const string Pages = "src/Web/SipatOnline.Web/src/";

    [Theory]
    [InlineData("chat/ChatNotice.tsx")]
    [InlineData("chat/ChatExports.tsx")]
    [InlineData("chat/ChatLaw.tsx")]
    [InlineData("comments/desk/CommentsTabs.tsx")]
    [InlineData("comments/desk/useModeration.ts")]
    [InlineData("legal/LegalPage.tsx")]
    public void The_pages_say_how_long_the_chat_and_the_comments_are_kept(string page) => Says(page, $"{ChatLimits.KeptDays} dias");

    [Theory]
    [InlineData("chat/ChatLaw.tsx")]
    [InlineData("legal/LegalPage.tsx")]
    public void The_pages_say_how_long_a_request_for_help_is_kept(string page) => Says(page, $"{HelpLimits.KeptDays * 12 / 365} meses");

    [Fact]
    public void The_notice_says_how_long_a_signup_waits() => Says("legal/LegalPage.tsx", $"sem resposta, em {SignupOptions.PendingKeptDays} dias");

    private static void Says(string page, string period) =>
        Assert.Contains(period, RepositoryFiles.Read(Pages + page), StringComparison.Ordinal);
}
