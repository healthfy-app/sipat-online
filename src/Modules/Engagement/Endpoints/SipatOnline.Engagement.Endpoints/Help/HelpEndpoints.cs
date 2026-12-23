using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Engagement.Application.Help;
using SipatOnline.Engagement.Application.Help.Counters;
using SipatOnline.Engagement.Application.Help.Faq;
using SipatOnline.Engagement.Application.Help.Lists;
using SipatOnline.Engagement.Application.Help.Requests;

namespace SipatOnline.Engagement.Endpoints.Help;

/// <summary>
/// The help inside the chat, on its three sides. <c>/api/help</c>: a person of the company asks its administration. <c>/api/admin/help</c>:
/// the administration answers them, and asks the operation for support (the operation inside the company uses the same
/// routes). <c>/api/platform/help</c>: the operation answers the support of every company and writes the frequent questions.
/// What is new in it comes with the state of the chat (<c>/api/chat/state</c>), and is asked for nowhere else.
/// </summary>
public static class HelpEndpoints
{
    // two thousand characters, or an answer of the frequent questions, with every one of them escaped still fits
    private const int BodyLimit = 64 * 1024;

    public static IEndpointRouteBuilder MapHelpEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var person = endpoints.MapGroup("/api/help").RequireAuthorization().WithTags("Help").WithMetadata(new RequestSizeLimitAttribute(BodyLimit));
        person.MapGet("", async (HttpContext context, IUseCase<HelpHomeQuery, HelpHome> home, CancellationToken token) =>
            EngagementHttp.Fresh(context, await home.HandleAsync(new HelpHomeQuery(), token)));
        person.MapPost("/requests", async (HelpAsk ask, IUseCase<OpenHelpCommand, HelpThread> open, CancellationToken token) =>
            EngagementHttp.Shown(await open.HandleAsync(new OpenHelpCommand(ask), token)));
        person.MapHelpThread("/requests/{id:long}", HelpCounter.Person, marksRead: true);

        var desk = endpoints.MapGroup("/api/admin/help").RequireAuthorization("ManageUnits").WithTags("Help desk").WithMetadata(new RequestSizeLimitAttribute(BodyLimit));
        // view: waiting | answered | closed | all
        desk.MapGet("/requests", async (string? view, string? subject, string? q, int? offset, HttpContext context, IUseCase<HelpDeskQuery, HelpDesk> list,
            CancellationToken token) => EngagementHttp.Fresh(context, await list.HandleAsync(new HelpDeskQuery(view, subject, q, offset ?? 0), token)));
        desk.MapHelpThread("/requests/{id:long}", HelpCounter.Desk);
        // what the administration asks the operation, also once the company is closed. view: open | closed | all
        var support = desk.MapGroup("/support").RequireAuthorization("ManageCompany").WhenCompanyCloses(StillAnswers.Administrators);
        support.MapGet("", async (string? view, int? offset, HttpContext context, IUseCase<HelpSupportQuery, HelpSupport> list, CancellationToken token) =>
            EngagementHttp.Fresh(context, await list.HandleAsync(new HelpSupportQuery(view, offset ?? 0), token)));
        support.MapPost("", async (HelpAsk ask, IUseCase<AskSupportCommand, HelpThread> asking, CancellationToken token) =>
            EngagementHttp.Shown(await asking.HandleAsync(new AskSupportCommand(ask), token)));
        support.MapHelpThread("/{id:long}", HelpCounter.Support, marksRead: true);

        var platform = endpoints.MapGroup("/api/platform/help").RequireAuthorization("ManagePlatform").WithTags("Help of the platform").WithMetadata(new RequestSizeLimitAttribute(BodyLimit));
        // view: waiting | answered | closed (what the companies asked) | participants (what their people asked them; status: one of those)
        platform.MapGet("/requests", async (string? view, string? status, Guid? companyId, string? subject, string? q, int? offset, HttpContext context,
            IUseCase<OperationHelpQuery, HelpOperationDesk> list, CancellationToken token) =>
            EngagementHttp.Fresh(context, await list.HandleAsync(new OperationHelpQuery(view, status, companyId, subject, q, offset ?? 0), token)));
        platform.MapGet("/attention", async (HttpContext context, IUseCase<OperationAttentionQuery, HelpOperationAttention> attention, CancellationToken token) =>
            EngagementHttp.Fresh(context, await attention.HandleAsync(new OperationAttentionQuery(), token)));
        platform.MapHelpThread("/requests/{id:long}", HelpCounter.Operation);
        platform.MapGet("/faq", async (HttpContext context, IUseCase<FaqDeskQuery, HelpFaqDesk> faq, CancellationToken token) =>
            EngagementHttp.Fresh(context, await faq.HandleAsync(new FaqDeskQuery(), token)));
        platform.MapPost("/faq", async (HelpArticleDraft draft, IUseCase<SaveFaqCommand, HelpArticleRow> save, CancellationToken token) =>
            EngagementHttp.Shown(await save.HandleAsync(new SaveFaqCommand(null, draft), token)));
        platform.MapPut("/faq/order", async (HelpOrder order, IUseCase<OrderFaqCommand, Done> reorder, CancellationToken token) =>
            EngagementHttp.Done(await reorder.HandleAsync(new OrderFaqCommand(order.Ids), token)));
        platform.MapPut("/faq/{id:guid}", async (Guid id, HelpArticleDraft draft, IUseCase<SaveFaqCommand, HelpArticleRow> save, CancellationToken token) =>
            EngagementHttp.Shown(await save.HandleAsync(new SaveFaqCommand(id, draft), token)));
        platform.MapDelete("/faq/{id:guid}", async (Guid id, IUseCase<RemoveFaqCommand, Done> remove, CancellationToken token) =>
            EngagementHttp.Done(await remove.HandleAsync(new RemoveFaqCommand(id), token)));

        return endpoints;
    }
}
