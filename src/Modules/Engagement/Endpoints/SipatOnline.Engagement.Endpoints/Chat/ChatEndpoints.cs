using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Engagement.Application.Chat.Conversation;
using SipatOnline.Engagement.Application.Chat.Moderation;
using SipatOnline.Engagement.Application.Chat.Platform;
using SipatOnline.Engagement.Application.Chat;

namespace SipatOnline.Engagement.Endpoints.Chat;

/// <summary>
/// The company's chat. The same routes answer at two places: <c>/api/chat</c>, for the people of a company at the
/// company's own address, and <c>/api/admin/chat</c>, for the operation inside a company. What only the operation
/// decides (where the chat is on, the blocked words) is under <c>/api/platform/chat</c>.
/// </summary>
public static class ChatEndpoints
{
    private const string Spreadsheet = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    public static IEndpointRouteBuilder MapChatEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var own = endpoints.MapGroup("/api/chat").RequireAuthorization().WithTags("Chat");
        MapReading(own);
        // the administrator of a closed company still talks to the operation; it sends nothing before its notice is accepted
        MapTalk(own.MapGroup("").WhenCompanyCloses(StillAnswers.Administrators));
        MapModeration(own);
        // from outside the company: the manager of its partner only reads the conversations; the rest is the operation's
        MapReading(endpoints.MapGroup("/api/admin/chat").RequireAuthorization("ReadCompanyChat").WithTags("Chat"));
        var operation = endpoints.MapGroup("/api/admin/chat").RequireAuthorization("ManagePlatform").WithTags("Chat");
        MapTalk(operation);
        MapModeration(operation);

        var platform = endpoints.MapGroup("/api/platform/chat").RequireAuthorization("ManagePlatform").WithTags("Chat");
        // the companies whose chat who asks reads: the operation's every company, and a partner's own (read at its address)
        Delegate companies = async (IUseCase<ChatCompaniesQuery, IReadOnlyList<ChatCompanySwitch>> list, CancellationToken token) =>
            EngagementHttp.Shown(await list.HandleAsync(new ChatCompaniesQuery(), token));
        platform.MapGet("/companies", companies);
        endpoints.MapGet("/api/partner/chat/companies", companies).RequireAuthorization("SeePartner").WithTags("Chat");
        platform.MapPut("/companies/{companyId:guid}", async (Guid companyId, ChatSwitchRequest request, IUseCase<SwitchChatCommand, Done> chat, CancellationToken token) =>
            EngagementHttp.Done(await chat.HandleAsync(new SwitchChatCommand(companyId, request.Enabled), token)));
        platform.MapPut("/companies/{companyId:guid}/units/{unitId:guid}", async (Guid companyId, Guid unitId, ChatSwitchRequest request,
            IUseCase<SwitchChatUnitCommand, Done> unit, CancellationToken token) =>
            EngagementHttp.Done(await unit.HandleAsync(new SwitchChatUnitCommand(companyId, unitId, request.Enabled), token)));
        platform.MapPut("/companies/{companyId:guid}/help", async (Guid companyId, ChatSwitchRequest request, IUseCase<SwitchHelpCommand, Done> help,
            CancellationToken token) => EngagementHttp.Done(await help.HandleAsync(new SwitchHelpCommand(companyId, request.Enabled), token)));
        platform.MapGet("/words", async (IUseCase<BlockedWordsQuery, IReadOnlyList<ChatBlockedWord>> words, CancellationToken token) =>
            EngagementHttp.Shown(await words.HandleAsync(new BlockedWordsQuery(), token)));
        platform.MapPost("/words", async (ChatWordsRequest request, IUseCase<AddBlockedWordsCommand, IReadOnlyList<ChatBlockedWord>> add, CancellationToken token) =>
            EngagementHttp.Shown(await add.HandleAsync(new AddBlockedWordsCommand(request.Words), token)));
        platform.MapDelete("/words/{wordId:guid}", async (Guid wordId, IUseCase<RemoveBlockedWordCommand, Done> remove, CancellationToken token) =>
            EngagementHttp.Done(await remove.HandleAsync(new RemoveBlockedWordCommand(wordId), token)));

        platform.MapGet("/companies/{companyId:guid}/exports", async (Guid companyId, IUseCase<ChatExportsQuery, IReadOnlyList<ChatExportLine>> exports,
            CancellationToken token) => EngagementHttp.Shown(await exports.HandleAsync(new ChatExportsQuery(companyId), token)));
        platform.MapPost("/companies/{companyId:guid}/exports", async (Guid companyId, ChatExportRequest request, HttpContext context,
            IUseCase<ExportChatCommand, ChatExportFile> export, CancellationToken token) =>
            (await export.HandleAsync(new ExportChatCommand(companyId, request), token)).ToHttp(file =>
            {
                context.Response.Headers.CacheControl = "no-store";
                context.Response.Headers["X-Content-SHA256"] = file.Sha256;
                return TypedResults.File(file.Data, Spreadsheet, file.Name);
            })).HandsOver(Spreadsheet);
        platform.MapPost("/companies/{companyId:guid}/release", async (Guid companyId, ChatReleaseRequest request, IUseCase<ReleaseChatCommand, Done> release,
            CancellationToken token) => EngagementHttp.Done(await release.HandleAsync(new ReleaseChatCommand(companyId, request.From, request.To), token)));

        return endpoints;
    }

    private static void MapReading(RouteGroupBuilder chat)
    {
        chat.MapGet("/state", async (HttpContext context, IUseCase<ChatStateQuery, ChatState> state, CancellationToken token) =>
            EngagementHttp.Fresh(context, await state.HandleAsync(new ChatStateQuery(), token)));
        chat.MapGet("/messages", async (string? group, long? after, long? before, HttpContext context, IUseCase<ChatMessagesQuery, ChatPage> messages,
            CancellationToken token) => EngagementHttp.Fresh(context, await messages.HandleAsync(new ChatMessagesQuery(group, after, before), token)));
    }

    private static void MapTalk(RouteGroupBuilder chat)
    {
        chat.MapPost("/accept", async (IUseCase<AcceptChatNoticeCommand, Done> accept, CancellationToken token) =>
            EngagementHttp.Done(await accept.HandleAsync(new AcceptChatNoticeCommand(), token)));
        chat.MapPost("/messages", async (ChatSendRequest request, IUseCase<SendChatMessageCommand, ChatMessage> send, CancellationToken token) =>
            EngagementHttp.Shown(await send.HandleAsync(new SendChatMessageCommand(request.Group, request.Text), token)));
        chat.MapPost("/read", async (ChatReadRequest request, IUseCase<MarkChatReadCommand, Done> read, CancellationToken token) =>
            EngagementHttp.Done(await read.HandleAsync(new MarkChatReadCommand(request.Group, request.LastId), token)));
    }

    private static void MapModeration(RouteGroupBuilder chat)
    {
        chat.MapPost("/messages/{messageId:long}/remove", async (long messageId, ChatReasonRequest request, IUseCase<RemoveChatMessageCommand, Done> remove,
            CancellationToken token) => EngagementHttp.Done(await remove.HandleAsync(new RemoveChatMessageCommand(messageId, request.Reason), token)));
        chat.MapPost("/messages/{messageId:long}/report", async (long messageId, ChatReasonRequest request, IUseCase<ReportChatMessageCommand, Done> report,
            CancellationToken token) => EngagementHttp.Done(await report.HandleAsync(new ReportChatMessageCommand(messageId, request.Reason, request.Category), token)));
        chat.MapGet("/reports", async (IUseCase<ChatReportsQuery, IReadOnlyList<ChatReport>> reports, CancellationToken token) =>
            EngagementHttp.Shown(await reports.HandleAsync(new ChatReportsQuery(), token)));
        chat.MapPost("/reports/{reportId:guid}/dismiss", async (Guid reportId, IUseCase<DismissChatReportCommand, Done> dismiss, CancellationToken token) =>
            EngagementHttp.Done(await dismiss.HandleAsync(new DismissChatReportCommand(reportId), token)));
        chat.MapGet("/muted", async (IUseCase<ChatMutedQuery, IReadOnlyList<ChatMuted>> muted, CancellationToken token) =>
            EngagementHttp.Shown(await muted.HandleAsync(new ChatMutedQuery(), token)));
        chat.MapPut("/muted/{userId:guid}", async (Guid userId, ChatMuteRequest request, IUseCase<MuteChatPersonCommand, Done> mute, CancellationToken token) =>
            EngagementHttp.Done(await mute.HandleAsync(new MuteChatPersonCommand(userId, request.Muted, request.Reason), token)));
        chat.MapGet("/audit", async (IUseCase<ChatAuditQuery, IReadOnlyList<ChatAuditLine>> audit, CancellationToken token) =>
            EngagementHttp.Shown(await audit.HandleAsync(new ChatAuditQuery(), token)));
    }
}
