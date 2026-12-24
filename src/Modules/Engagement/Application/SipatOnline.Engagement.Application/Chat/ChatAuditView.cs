namespace SipatOnline.Engagement.Application.Chat;

/// <summary>What was done in the chat, as the administrator of the company reads it.</summary>
public static class ChatAuditView
{
    private const string Reporter = "Uma pessoa do grupo";

    /// <summary>Who reports is never named (Lei 14.457/2022, art. 23, II). What is not a person, or is of an account that is gone, is read as it was written.</summary>
    /// <param name="names">How each account is named.</param>
    public static ChatAuditLine Of(ChatAct act, IReadOnlyDictionary<Guid, string> names)
    {
        string Name(string value) => Guid.TryParse(value, out var id) && names.TryGetValue(id, out var name) ? name : value;
        return new ChatAuditLine(act.At, act.Action, act.Action == ChatAuditActions.MessageReported ? Reporter : Name(act.Actor), act.OnPerson ? Name(act.Subject) : act.Subject);
    }
}
