using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Help.Lists;

namespace SipatOnline.Engagement.Application.Help.Requests;

/// <summary>One more message in a request, from the side it is written at.</summary>
public sealed class WriteHelpRequest(HelpChanges changes, HelpConversation conversation, IHelpQueries queries) : IUseCase<WriteHelpCommand, HelpThread>
{
    public async Task<Result<HelpThread>> HandleAsync(WriteHelpCommand command, CancellationToken cancellationToken)
    {
        var written = await changes.ChangeAsync(command.Counter, command.Id, (at, token) => conversation.WriteAsync(at, command.Text, token), cancellationToken);
        return written.IsSuccess
            ? Result<HelpThread>.Success(await queries.ThreadAsync(written.Value.Request, written.Value.Reader, cancellationToken))
            : written.Error;
    }
}
