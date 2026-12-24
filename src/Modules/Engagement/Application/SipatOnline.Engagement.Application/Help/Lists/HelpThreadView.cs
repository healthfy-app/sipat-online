using SipatOnline.Engagement.Domain.Help;
using SipatOnline.Engagement.Domain.Text;

namespace SipatOnline.Engagement.Application.Help.Lists;

/// <summary>A request with its conversation, as one person reads it.</summary>
public static class HelpThreadView
{
    /// <summary>
    /// Only the operation reads whose company it is and the frequent question that came out of it. The requests it is tied
    /// to are read by who sees both sides of them (<see cref="HelpReader.SeesTies"/>).
    /// </summary>
    public static HelpThread Of(HelpRequest request, HelpReader reader, HelpThreadRows rows)
    {
        var requester = rows.People.GetValueOrDefault(request.RequesterId);
        return new HelpThread(request.Id, request.Subject, HelpNames.Of(request.Status), request.ToOperation, reader.Asking, reader.CanAnswer, request.OpenedAt, request.WaitingSince,
            SpeakerNames.Of(requester?.Name), requester?.Picture, requester?.Unit, requester?.Sector, reader.Operation ? rows.Company : null, request.TenantId, request.Page, request.Device,
            reader.SeesTies ? rows.Origin : null, reader.SeesTies ? rows.Support : null, reader.Operation ? request.ArticleId : null,
            rows.Said.Select(entry => Message(entry, reader, rows.People.GetValueOrDefault(entry.AuthorId))).ToArray());
    }

    /// <summary>A request another one is tied to.</summary>
    /// <param name="requester">The name of who asked; null when the account is gone.</param>
    public static HelpReference Tie(long id, string? requester, string subject, string excerpt, HelpStatus status) =>
        new(id, SpeakerNames.Of(requester), subject, excerpt, HelpNames.Of(status));

    /// <summary>The operation writes as itself, without a picture; who of it wrote, only the operation knows.</summary>
    private static HelpMessage Message(HelpEntry entry, HelpReader reader, HelpPerson? author)
    {
        var operation = entry.Side == HelpSide.Operation;
        return new HelpMessage(entry.Id, HelpNames.Of(entry.Side), SpeakerNames.Of(author?.Name, operation), operation ? null : author?.Picture, entry.AuthorId == reader.User,
            entry.Body, entry.SentAt, operation && reader.Operation ? author?.Name : null);
    }
}
