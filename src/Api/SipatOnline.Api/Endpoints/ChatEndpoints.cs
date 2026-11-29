using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Chat;

namespace SipatOnline.Api.Endpoints;

/// <summary>
/// The company's chat. The same routes answer at two places: <c>/api/chat</c>, for the people of a company at the
/// company's own address, and <c>/api/admin/chat</c>, for the operation inside a company. What only the operation
/// decides (where the chat is on, the blocked words) is under <c>/api/platform/chat</c>.
/// </summary>
public static class ChatEndpoints
{
    public static IEndpointRouteBuilder MapChatEndpoints(this IEndpointRouteBuilder endpoints)
    {
        Map(endpoints.MapGroup("/api/chat").RequireAuthorization().WithTags("Chat"));
        Map(endpoints.MapGroup("/api/admin/chat").RequireAuthorization("ManagePlatform").WithTags("Chat"));

        var platform = endpoints.MapGroup("/api/platform/chat").RequireAuthorization("ManagePlatform").WithTags("Chat");
        platform.MapGet("/companies", async (ChatAdministrationService service, CancellationToken token) =>
            Answer(await service.CompaniesAsync(token)));
        platform.MapPut("/companies/{companyId:guid}", async (Guid companyId, ChatSwitchRequest request, ChatAdministrationService service, CancellationToken token) =>
            Answer(await service.SetCompanyAsync(companyId, request.Enabled, token)));
        platform.MapPut("/companies/{companyId:guid}/units/{unitId:guid}", async (Guid companyId, Guid unitId, ChatSwitchRequest request,
            ChatAdministrationService service, CancellationToken token) => Answer(await service.SetUnitAsync(companyId, unitId, request.Enabled, token)));
        platform.MapGet("/words", async (ChatAdministrationService service, CancellationToken token) => Answer(await service.WordsAsync(token)));
        platform.MapPost("/words", async (ChatWordsRequest request, ChatAdministrationService service, CancellationToken token) =>
            Answer(await service.AddWordsAsync(request.Words, token)));
        platform.MapDelete("/words/{wordId:guid}", async (Guid wordId, ChatAdministrationService service, CancellationToken token) =>
            Answer(await service.RemoveWordAsync(wordId, token)));

        platform.MapGet("/companies/{companyId:guid}/exports", async (Guid companyId, ChatExportService service, CancellationToken token) =>
            Answer(await service.ListAsync(companyId, token)));
        platform.MapPost("/companies/{companyId:guid}/exports", async (Guid companyId, ChatExportRequest request, HttpContext context,
            ChatExportService service, CancellationToken token) =>
        {
            var result = await service.ExportAsync(companyId, request, token);
            if (!result.IsSuccess) return ToProblem(result.Error);
            context.Response.Headers.CacheControl = "no-store";
            context.Response.Headers["X-Content-SHA256"] = result.Value.Sha256;
            return Results.File(result.Value.Data, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", result.Value.Name);
        });
        platform.MapPost("/companies/{companyId:guid}/release", async (Guid companyId, ChatReleaseRequest request, ChatExportService service, CancellationToken token) =>
            Answer(await service.ReleaseAsync(companyId, request.From, request.To, token)));

        var profile = endpoints.MapGroup("/api/profile").RequireAuthorization().WithTags("Profile");
        profile.MapGet("/picture/{userId:guid}", async (Guid userId, string? v, HttpContext context, ProfilePictureService pictures, CancellationToken token) =>
        {
            if (await pictures.ReadAsync(userId, token) is not { } data) return Results.NotFound();
            context.Response.Headers.XContentTypeOptions = "nosniff";
            return VersionedPicture.File(context, v, data, "image/jpeg");
        });
        profile.MapPut("/picture", async (ProfilePictureRequest request, ProfilePictureService pictures, CancellationToken token) =>
        {
            var result = await pictures.SaveAsync(request.PictureBase64, token);
            return result.IsSuccess ? Results.Ok(new { picture = result.Value }) : ToProblem(result.Error);
        }).WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(700_000));
        profile.MapDelete("/picture", async (ProfilePictureService pictures, CancellationToken token) => Answer(await pictures.RemoveAsync(null, token)));

        // LGPD, art. 18: the person reads and keeps what the platform has about them
        endpoints.MapGet("/api/privacy/my-data", async (HttpContext context, PersonalDataService data, CancellationToken token) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return await data.MineAsync(token) is { } mine ? Results.Ok(mine) : Results.Unauthorized();
        }).RequireAuthorization().WithTags("Privacy");

        return endpoints;
    }

    private static void Map(RouteGroupBuilder chat)
    {
        chat.MapGet("/state", async (HttpContext context, ChatService service, CancellationToken token) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return Answer(await service.StateAsync(token));
        });
        chat.MapPost("/accept", async (ChatService service, CancellationToken token) => Answer(await service.AcceptAsync(token)));
        chat.MapGet("/messages", async (string? group, long? after, long? before, HttpContext context, ChatService service, CancellationToken token) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return Answer(await service.MessagesAsync(group, after, before, token));
        });
        chat.MapPost("/messages", async (ChatSendRequest request, ChatService service, CancellationToken token) =>
            Answer(await service.SendAsync(request.Group, request.Text, token)));
        chat.MapPost("/read", async (ChatReadRequest request, ChatService service, CancellationToken token) =>
            Answer(await service.ReadAsync(request.Group, request.LastId, token)));
        chat.MapPost("/messages/{messageId:long}/remove", async (long messageId, ChatReasonRequest request, ChatService service, CancellationToken token) =>
            Answer(await service.RemoveAsync(messageId, request.Reason, token)));
        chat.MapPost("/messages/{messageId:long}/report", async (long messageId, ChatReasonRequest request, ChatService service, CancellationToken token) =>
            Answer(await service.ReportAsync(messageId, request.Reason, request.Category, token)));
        chat.MapGet("/reports", async (ChatService service, CancellationToken token) => Answer(await service.ReportsAsync(token)));
        chat.MapPost("/reports/{reportId:guid}/dismiss", async (Guid reportId, ChatService service, CancellationToken token) =>
            Answer(await service.DismissReportAsync(reportId, token)));
        chat.MapGet("/muted", async (ChatService service, CancellationToken token) => Answer(await service.MutedAsync(token)));
        chat.MapPut("/muted/{userId:guid}", async (Guid userId, ChatMuteRequest request, ChatService service, CancellationToken token) =>
            Answer(await service.MuteAsync(userId, request.Muted, request.Reason, token)));
        chat.MapGet("/audit", async (ChatService service, CancellationToken token) => Answer(await service.AuditAsync(token)));
        chat.MapDelete("/pictures/{userId:guid}", async (Guid userId, ProfilePictureService pictures, CancellationToken token) =>
            Answer(await pictures.RemoveAsync(userId, token)));
    }

    private static IResult Answer<T>(Result<T> result) where T : notnull =>
        result.IsSuccess ? result.Value is bool ? Results.NoContent() : Results.Ok(result.Value) : ToProblem(result.Error);

    private static IResult ToProblem(DomainError error) => Results.Problem(
        statusCode: error.Code switch
        {
            "chat.unavailable" or "chat.forbidden" or "chat.muted" or "picture.forbidden" => StatusCodes.Status403Forbidden,
            "chat.not_found" => StatusCodes.Status404NotFound,
            "chat.notice.required" or "chat.plan.required" => StatusCodes.Status409Conflict,
            "chat.word.blocked" => StatusCodes.Status422UnprocessableEntity,
            "chat.too_fast" => StatusCodes.Status429TooManyRequests,
            _ => StatusCodes.Status400BadRequest
        },
        title: error.Code,
        detail: error.Message,
        extensions: new Dictionary<string, object?> { ["code"] = error.Code });
}

public sealed record ChatSendRequest(string? Group, string? Text);

public sealed record ChatReadRequest(string? Group, long LastId);

public sealed record ChatReasonRequest(string? Reason = null, string? Category = null);

public sealed record ChatReleaseRequest(DateOnly From, DateOnly To);

public sealed record ChatMuteRequest(bool Muted, string? Reason = null);

public sealed record ChatSwitchRequest(bool Enabled);

public sealed record ChatWordsRequest(IReadOnlyList<string>? Words);

public sealed record ProfilePictureRequest(string? PictureBase64);
