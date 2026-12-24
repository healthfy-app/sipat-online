using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Auditing;
using SipatOnline.Engagement.Application.Help.Counters;

namespace SipatOnline.Engagement.Application.Help.Requests;

/// <summary>The side that asked has read the answers up to a message. Where reading does not count, nothing changes.</summary>
public sealed class ReadHelpAnswers(HelpChanges changes, IHelpRequestStore requests) : IUseCase<ReadHelpCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(ReadHelpCommand command, CancellationToken cancellationToken) =>
        (await changes.ChangeAsync(command.Counter, command.Id, (at, token) => ReadAsync(at, command.LastId, token), cancellationToken)).AsDone();

    private async Task<Result<ChangeTrace>> ReadAsync(HelpAtCounter at, long lastId, CancellationToken cancellationToken)
    {
        if (at.Counter.MarksRead(at.Viewer) && at.Request.ReadUpTo(lastId)) await requests.UpdateAsync(at.Request, cancellationToken);
        return ChangeTrace.None;
    }
}
