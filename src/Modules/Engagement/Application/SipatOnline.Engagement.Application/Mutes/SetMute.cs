using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Auditing;
using SipatOnline.Engagement.Application.Chat;
using SipatOnline.Engagement.Domain.Mutes;

namespace SipatOnline.Engagement.Application.Mutes;

/// <summary>
/// Silences a person, or lets them write again. The chat and the comments are one list and one rule: only someone within
/// the reach of who moderates, and nobody silences themselves (letting oneself write again is no harm, and stays possible).
/// </summary>
public sealed class SetMute(IMuteList mutes, AuditedChange changes, AuditLines lines, TimeProvider clock)
{
    public async Task<Result<Done>> SetAsync(MuteOrder order, MuteRefusals refusals, CancellationToken cancellationToken)
    {
        if (order.Muted && order.Person == order.By) return refusals.Self;
        if (!await mutes.ReachesAsync(order.Tenant, order.Reach, order.Person, cancellationToken)) return refusals.NoPerson;
        return await changes.KeepAsync(
            async token => ChangeTrace.When(
                await mutes.SetAsync(order, clock.GetUtcNow(), token),
                lines.OnPerson(order.Muted ? ChatAuditActions.PersonMuted : ChatAuditActions.PersonUnmuted, order.Person)),
            cancellationToken);
    }
}
