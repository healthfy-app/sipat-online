using SipatOnline.Engagement.Application.Chat;

namespace SipatOnline.Application.UnitTests.Engagement;

public sealed class ChatAuditViewTests
{
    private static readonly Guid Ana = Guid.NewGuid();
    private static readonly Dictionary<Guid, string> Names = new() { [Ana] = "Ana" };

    private static ChatAuditLine Line(string action, string actor, string subject, bool onPerson = false) =>
        ChatAuditView.Of(new ChatAct(DateTimeOffset.UnixEpoch, action, actor, subject, onPerson), Names);

    [Fact]
    public void Who_reports_is_never_named()
    {
        var line = Line(ChatAuditActions.MessageReported, $"{Ana}", "42");

        Assert.Equal(("Uma pessoa do grupo", "42"), (line.Actor, line.Subject));
    }

    [Fact]
    public void People_are_named_and_what_is_not_known_stays_as_it_was_written()
    {
        var gone = Guid.NewGuid();
        var muted = Line(ChatAuditActions.PersonMuted, $"{Ana}", $"{gone}", onPerson: true);
        var removed = Line(ChatAuditActions.MessageRemoved, "system", $"{Ana}");

        Assert.Equal(("Ana", $"{gone}"), (muted.Actor, muted.Subject));
        Assert.Equal(("system", $"{Ana}"), (removed.Actor, removed.Subject));
    }
}
