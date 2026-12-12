using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Help.Counters;

namespace SipatOnline.Engagement.Application.Help.Requests;

/// <summary>One more message in a request, from the side it is written at.</summary>
public sealed class WriteHelpRequest(HelpCounters counters, HelpConversation conversation, IHelpQueries queries) : IUseCase<WriteHelpCommand, HelpThread>
{
    public async Task<Result<HelpThread>> HandleAsync(WriteHelpCommand command, CancellationToken cancellationToken)
    {
        var found = await counters.FindAsync(command.Counter, command.Id, cancellationToken);
        if (!found.IsSuccess) return Result<HelpThread>.Failure(found.Error);
        var (counter, viewer, request) = found.Value;
        var side = counter.SideFor(viewer, request);
        if (!side.IsSuccess) return Result<HelpThread>.Failure(side.Error);
        var written = await conversation.WriteAsync(request, viewer.User, side.Value, command.Text, cancellationToken);
        return written.IsSuccess
            ? Result<HelpThread>.Success(await queries.ThreadAsync(request, found.Value.Reader, cancellationToken))
            : Result<HelpThread>.Failure(written.Error);
    }
}
