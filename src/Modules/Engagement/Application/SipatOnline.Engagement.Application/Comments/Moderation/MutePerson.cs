using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Mutes;
using SipatOnline.Engagement.Domain.Comments;
using SipatOnline.Engagement.Domain.Mutes;

namespace SipatOnline.Engagement.Application.Comments.Moderation;

/// <summary>Silences a person of the company from a comment of theirs, or lets them write again: see <see cref="SetMute"/>.</summary>
public sealed class MutePerson(CommentAccess access, SetMute mute) : IUseCase<MutePersonCommand, Done>
{
    private static readonly MuteRefusals Refusals = new(CommentErrors.MuteSelf, CommentErrors.NoPerson);

    public async Task<Result<Done>> HandleAsync(MutePersonCommand command, CancellationToken cancellationToken)
    {
        var found = await access.ModeratorAsync(cancellationToken);
        if (!found.IsSuccess) return found.Error;
        var viewer = found.Value;
        return await mute.SetAsync(new MuteOrder(viewer.Tenant, viewer.User, viewer.Reach, command.UserId, command.Muted, CommentDeskWords.MutedFromComment), Refusals, cancellationToken);
    }
}
