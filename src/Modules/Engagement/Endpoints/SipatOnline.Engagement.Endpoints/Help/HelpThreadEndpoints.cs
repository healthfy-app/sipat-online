using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Help.Counters;
using SipatOnline.Engagement.Application.Help.Lists;
using SipatOnline.Engagement.Application.Help.Requests;

namespace SipatOnline.Engagement.Endpoints.Help;

/// <summary>One request, at one side of the help: read it, write in it, close it and, where the side asked, say what was read.</summary>
public static class HelpThreadEndpoints
{
    /// <param name="path">Where a request is, with its <c>{id:long}</c>.</param>
    public static void MapHelpThread(this IEndpointRouteBuilder group, string path, HelpCounter counter, bool marksRead = false)
    {
        group.MapGet(path, async (long id, HttpContext context, IUseCase<HelpRequestQuery, HelpThread> show, CancellationToken token) =>
            EngagementHttp.Fresh(context, await show.HandleAsync(new HelpRequestQuery(counter, id), token)));
        group.MapPost($"{path}/messages", async (long id, HelpText message, IUseCase<WriteHelpCommand, HelpThread> write, CancellationToken token) =>
            EngagementHttp.Shown(await write.HandleAsync(new WriteHelpCommand(counter, id, message.Text), token)));
        group.MapPost($"{path}/close", async (long id, IUseCase<CloseHelpCommand, HelpThread> close, CancellationToken token) =>
            EngagementHttp.Shown(await close.HandleAsync(new CloseHelpCommand(counter, id), token)));
        if (!marksRead) return;
        group.MapPost($"{path}/read", async (long id, HelpRead read, IUseCase<ReadHelpCommand, Done> mark, CancellationToken token) =>
            EngagementHttp.Done(await mark.HandleAsync(new ReadHelpCommand(counter, id, read.LastId), token)));
    }
}
