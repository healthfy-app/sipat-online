using SipatOnline.Engagement.Domain.Help;
using SipatOnline.Engagement.Domain.Text;

namespace SipatOnline.Engagement.Application.Help.Lists;

/// <summary>A request as the lists show it.</summary>
public static class HelpRowView
{
    /// <param name="requester">Who asked; null when the account is gone.</param>
    /// <param name="company">The name of the company, in the lists that show every one's.</param>
    public static HelpRow Of(HelpRequest request, HelpPerson? requester, string? company) =>
        new(request.Id, request.Subject, HelpNames.Of(request.Status), request.Excerpt, SpeakerNames.Of(requester?.Name), requester?.Picture, requester?.Unit, company, request.TenantId,
            request.ToOperation, request.OpenedAt, request.LastMessageAt, request.WaitingSince, request.HasUnreadAnswer);
}
