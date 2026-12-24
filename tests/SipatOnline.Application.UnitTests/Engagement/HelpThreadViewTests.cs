using SipatOnline.Engagement.Application.Help;
using SipatOnline.Engagement.Application.Help.Lists;
using SipatOnline.Engagement.Domain.Help;
using SipatOnline.Engagement.Domain.Text;

namespace SipatOnline.Application.UnitTests.Engagement;

/// <summary>What each side reads of the same request.</summary>
public sealed class HelpThreadViewTests
{
    private static readonly Guid Company = Guid.NewGuid();
    private static readonly Guid Asker = Guid.NewGuid();
    private static readonly Guid Operator = Guid.NewGuid();
    private static readonly HelpReference Origin = HelpThreadView.Tie(1, null, "video", "Não abre", HelpStatus.Waiting);

    private static HelpThread Read(HelpReader reader)
    {
        var request = HelpRequest.Open(new HelpRequester(Company, Asker, ToOperation: true), HelpMatter.Of("video", "Não abre", originId: 1, null, null), DateTimeOffset.UnixEpoch);
        request.Became(Guid.NewGuid());
        HelpEntry[] said = [HelpEntry.Of(request, Asker, HelpSide.Requester, "Não abre", DateTimeOffset.UnixEpoch), HelpEntry.Of(request, Operator, HelpSide.Operation, "Já abre", DateTimeOffset.UnixEpoch)];
        var people = new Dictionary<Guid, HelpPerson> { [Operator] = new("Rita", "/rita", null, null) };
        return HelpThreadView.Of(request, reader, new HelpThreadRows(said, people, Origin, null, "Empresa"));
    }

    [Fact]
    public void To_the_company_the_operation_is_one_team_and_what_is_only_its_own_is_not_told()
    {
        var thread = Read(new HelpReader(Asker, Asking: true, CanAnswer: false, Operation: false, SeesTies: false));

        Assert.Equal((SpeakerNames.Unknown, true), (thread.Messages[0].Author, thread.Messages[0].Mine));
        Assert.Equal((SpeakerNames.Operation, null, null), (thread.Messages[1].Author, thread.Messages[1].Picture, thread.Messages[1].By));
        Assert.Equal((null, null, null), (thread.Company, thread.ArticleId, thread.Origin));
    }

    [Fact]
    public void The_operation_reads_who_of_it_wrote_and_of_which_company_it_is()
    {
        var thread = Read(new HelpReader(Operator, Asking: false, CanAnswer: true, Operation: true, SeesTies: true));

        Assert.Equal((SpeakerNames.Operation, "Rita", true), (thread.Messages[1].Author, thread.Messages[1].By, thread.Messages[1].Mine));
        Assert.Equal(("Empresa", Origin), (thread.Company, thread.Origin));
        Assert.NotNull(thread.ArticleId);
    }
}
