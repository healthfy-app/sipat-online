using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Help.Counters;

namespace SipatOnline.Engagement.Application.Help.Requests;

/// <summary>The side that asked has read the answers up to a message. Where reading does not count, nothing changes.</summary>
public sealed class ReadHelpAnswers(HelpCounters counters, HelpRecords records) : IUseCase<ReadHelpCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(ReadHelpCommand command, CancellationToken cancellationToken)
    {
        var found = await counters.FindAsync(command.Counter, command.Id, cancellationToken);
        if (!found.IsSuccess) return Result<bool>.Failure(found.Error);
        var (counter, viewer, request) = found.Value;
        if (counter.MarksRead(viewer)) await records.ReadAsync(request, command.LastId, cancellationToken);
        return Result<bool>.Success(true);
    }
}
