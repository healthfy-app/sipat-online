using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Chat;
using SipatOnline.Engagement.Domain.Chat;
using SipatOnline.Engagement.Domain.Text;

namespace SipatOnline.Application.UnitTests.Engagement;

public sealed class ChatMessageViewTests
{
    private static readonly Guid Me = Guid.NewGuid();
    private static readonly Guid Other = Guid.NewGuid();
    private static readonly ChatViewer Viewer = new(Guid.NewGuid(), Me, "Eu", null, false, CompanyReach.Administrator, true, true);

    [Theory]
    [InlineData(true, false, true, true, true)]
    [InlineData(false, true, false, true, false)]
    [InlineData(false, false, true, false, true)]
    public void The_partner_s_manager_comes_from_outside_and_does_not_moderate(bool operation, bool partner, bool moderates, bool outside, bool audits)
    {
        var viewer = Viewer with { Operation = operation, Reach = operation ? CompanyReach.Operation : partner ? CompanyReach.PartnerManager : CompanyReach.Administrator };

        Assert.Equal((moderates, outside, audits), (viewer.Moderates, viewer.Outside, viewer.Audits));
    }

    private static ChatLine Line(Guid author, bool operation = false, bool takenDown = false) =>
        new(1, author, operation, "Olá", DateTimeOffset.UnixEpoch, takenDown);

    [Fact]
    public void The_operation_writes_as_itself_without_a_picture_and_cannot_be_muted()
    {
        var message = ChatMessageView.Of(Viewer, Line(Other, operation: true), "Ana", "/picture", moderated: false, authorModerated: true);

        Assert.Equal(SpeakerNames.Operation, message.Author);
        Assert.Null(message.Picture);
        Assert.False(message.MayMute);
    }

    [Fact]
    public void A_gone_account_is_a_collaborator_and_a_person_shows_their_name_and_picture()
    {
        Assert.Equal(SpeakerNames.Unknown, ChatMessageView.Of(Viewer, Line(Other), null, null, false, false).Author);

        var message = ChatMessageView.Of(Viewer, Line(Other), "Ana", "/picture", moderated: false, authorModerated: true);
        Assert.Equal(("Ana", "/picture", false, true), (message.Author, message.Picture, message.Mine, message.MayMute));
        Assert.False(ChatMessageView.Of(Viewer, Line(Me), "Eu", null, false, true).MayMute);
    }

    [Fact]
    public void What_was_taken_down_keeps_its_place_and_only_who_moderates_it_reads_it()
    {
        var hidden = ChatMessageView.Of(Viewer, Line(Other, takenDown: true), "Ana", null, moderated: false, authorModerated: false);
        var moderated = ChatMessageView.Of(Viewer, Line(Other, takenDown: true), "Ana", null, moderated: true, authorModerated: false);

        Assert.Equal((true, (string?)null), (hidden.Removed, hidden.Body));
        Assert.Equal((true, "Olá", true), (moderated.Removed, moderated.Body, moderated.MayModerate));
    }
}
