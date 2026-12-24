using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Help;
using SipatOnline.Engagement.Application.Help.Counters;
using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Application.UnitTests.Engagement;

/// <summary>What the help is in the chat for each one who may be there.</summary>
public sealed class HelpChannelTests
{
    private static readonly HelpNews News = new(Waiting: 3, Unread: 2, Open: 5);

    private static ChatHelp Shown(CompanyReach reach, bool operation = false, bool partner = false) =>
        HelpChannel.Shown(new HelpViewer(Guid.NewGuid(), Guid.NewGuid(), operation, reach, Enabled: true, partner), News);

    [Fact]
    public void A_person_asks_and_a_coordinator_also_answers()
    {
        Assert.Equal(new ChatHelp(Asks: true, Answers: false, 3, 2, 5), Shown(CompanyReach.Collaborator));
        Assert.Equal(new ChatHelp(Asks: true, Answers: true, 3, 2, 5), Shown(CompanyReach.Coordinator([Guid.NewGuid()])));
    }

    [Fact]
    public void Who_administers_answers_and_has_the_support()
    {
        Assert.Equal(new ChatHelp(Asks: false, Answers: true, 3, 2, 5, Support: true), Shown(CompanyReach.Administrator));
        Assert.False(Shown(CompanyReach.PartnerManager, partner: true).Support);
    }

    [Fact]
    public void What_the_operation_answered_is_no_news_to_the_operation() =>
        Assert.Equal(new ChatHelp(Asks: false, Answers: true, 3, Unread: 0, 5, Support: true), Shown(CompanyReach.Operation, operation: true));
}
