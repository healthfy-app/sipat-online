using Microsoft.AspNetCore.Mvc;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Help;
using SipatOnline.Engagement.Infrastructure.Help;

namespace SipatOnline.Api.Endpoints;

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
        person.MapGet("", async (HttpContext context, HelpService service, CancellationToken token) => Fresh(context, await service.HomeAsync(token)));
        person.MapPost("/requests", async (HelpAsk ask, HelpService service, CancellationToken token) => Answer(await service.OpenAsync(ask, token)));
        person.MapGet("/requests/{id:long}", async (long id, HttpContext context, HelpService service, CancellationToken token) => Fresh(context, await service.GetAsync(id, token)));
        person.MapPost("/requests/{id:long}/messages", async (long id, HelpText message, HelpService service, CancellationToken token) =>
            Answer(await service.WriteAsync(id, message.Text, token)));
        person.MapPost("/requests/{id:long}/read", async (long id, HelpRead read, HelpService service, CancellationToken token) =>
            Answer(await service.ReadAsync(id, read.LastId, token)));
        person.MapPost("/requests/{id:long}/close", async (long id, HelpService service, CancellationToken token) => Answer(await service.CloseAsync(id, token)));

        var desk = endpoints.MapGroup("/api/admin/help").RequireAuthorization("ManageUnits").WithTags("Help desk").WithMetadata(new RequestSizeLimitAttribute(BodyLimit));
        // view: waiting | answered | closed | all
        desk.MapGet("/requests", async (string? view, string? subject, string? q, int? offset, HttpContext context, HelpDeskService service, CancellationToken token) =>
            Fresh(context, await service.ListAsync(view, subject, q, offset ?? 0, token)));
        desk.MapGet("/requests/{id:long}", async (long id, HttpContext context, HelpDeskService service, CancellationToken token) => Fresh(context, await service.GetAsync(id, token)));
        desk.MapPost("/requests/{id:long}/messages", async (long id, HelpText message, HelpDeskService service, CancellationToken token) =>
            Answer(await service.AnswerAsync(id, message.Text, token)));
        desk.MapPost("/requests/{id:long}/close", async (long id, HelpDeskService service, CancellationToken token) => Answer(await service.CloseAsync(id, token)));
        // what the administration asks the operation. view: open | closed | all
        var support = desk.MapGroup("/support").RequireAuthorization("ManageCompany");
        support.MapGet("", async (string? view, int? offset, HttpContext context, HelpDeskService service, CancellationToken token) =>
            Fresh(context, await service.SupportAsync(view, offset ?? 0, token)));
        support.MapPost("", async (HelpAsk ask, HelpDeskService service, CancellationToken token) => Answer(await service.AskAsync(ask, token)));
        support.MapGet("/{id:long}", async (long id, HttpContext context, HelpDeskService service, CancellationToken token) => Fresh(context, await service.SupportGetAsync(id, token)));
        support.MapPost("/{id:long}/messages", async (long id, HelpText message, HelpDeskService service, CancellationToken token) =>
            Answer(await service.SupportWriteAsync(id, message.Text, token)));
        support.MapPost("/{id:long}/read", async (long id, HelpRead read, HelpDeskService service, CancellationToken token) =>
            Answer(await service.SupportReadAsync(id, read.LastId, token)));
        support.MapPost("/{id:long}/close", async (long id, HelpDeskService service, CancellationToken token) => Answer(await service.SupportCloseAsync(id, token)));

        var platform = endpoints.MapGroup("/api/platform/help").RequireAuthorization("ManagePlatform").WithTags("Help of the platform").WithMetadata(new RequestSizeLimitAttribute(BodyLimit));
        // view: waiting | answered | closed (what the companies asked) | participants (what their people asked them; status: one of those)
        platform.MapGet("/requests", async (string? view, string? status, Guid? companyId, string? subject, string? q, int? offset, HttpContext context,
            HelpOperationService service, CancellationToken token) => Fresh(context, await service.ListAsync(view, status, companyId, subject, q, offset ?? 0, token)));
        platform.MapGet("/attention", async (HttpContext context, HelpOperationService service, CancellationToken token) => Fresh(context, await service.AttentionAsync(token)));
        platform.MapGet("/requests/{id:long}", async (long id, HttpContext context, HelpOperationService service, CancellationToken token) => Fresh(context, await service.GetAsync(id, token)));
        platform.MapPost("/requests/{id:long}/messages", async (long id, HelpText message, HelpOperationService service, CancellationToken token) =>
            Answer(await service.AnswerAsync(id, message.Text, token)));
        platform.MapPost("/requests/{id:long}/close", async (long id, HelpOperationService service, CancellationToken token) => Answer(await service.CloseAsync(id, token)));
        platform.MapGet("/faq", async (HttpContext context, HelpFaqService service, CancellationToken token) => Fresh(context, await service.DeskAsync(token)));
        platform.MapPost("/faq", async (HelpArticleDraft draft, HelpFaqService service, CancellationToken token) => Answer(await service.SaveAsync(null, draft, token)));
        platform.MapPut("/faq/order", async (HelpOrder order, HelpFaqService service, CancellationToken token) => Answer(await service.OrderAsync(order.Ids, token)));
        platform.MapPut("/faq/{id:guid}", async (Guid id, HelpArticleDraft draft, HelpFaqService service, CancellationToken token) => Answer(await service.SaveAsync(id, draft, token)));
        platform.MapDelete("/faq/{id:guid}", async (Guid id, HelpFaqService service, CancellationToken token) => Answer(await service.RemoveAsync(id, token)));

        return endpoints;
    }

    private static IResult Fresh<T>(HttpContext context, Result<T> result) where T : notnull
    {
        context.Response.Headers.CacheControl = "no-store";
        return Answer(result);
    }

    private static IResult Answer<T>(Result<T> result) where T : notnull =>
        result.IsSuccess ? result.Value is bool ? Results.NoContent() : Results.Ok(result.Value) : ToProblem(result.Error);

    private static IResult ToProblem(DomainError error) => Results.Problem(
        statusCode: error.Code switch
        {
            "help.forbidden" or "help.unavailable" => StatusCodes.Status403Forbidden,
            "help.not_found" => StatusCodes.Status404NotFound,
            "help.too_many" => StatusCodes.Status409Conflict,
            "help.too_fast" => StatusCodes.Status429TooManyRequests,
            _ => StatusCodes.Status400BadRequest
        },
        title: error.Code,
        detail: error.Message,
        extensions: new Dictionary<string, object?> { ["code"] = error.Code });
}

public sealed record HelpText(string? Text);

public sealed record HelpRead(long LastId);

public sealed record HelpOrder(IReadOnlyList<Guid>? Ids);
