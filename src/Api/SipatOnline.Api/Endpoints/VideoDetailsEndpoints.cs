using SipatOnline.Learning.Infrastructure.Captions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Dubs;

namespace SipatOnline.Api.Endpoints;

/// <summary>
/// The name and the picture of a video, from its card: the operation changes any video of its library; a company, its
/// own videos only. The picture shows on the card instead of a frame of the video itself.
/// </summary>
public static partial class PlatformCourseCatalogEndpoints
{
    private const long MaximumThumbnailBytes = CoverImageRules.MaximumSizeBytes;
    private const long MaximumCaptionBytes = 1_048_576;

    public static IEndpointRouteBuilder MapVideoDetailsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var platform = endpoints.MapGroup("/api/platform/catalog/videos/{videoId:guid}")
            .WithTags("Video details")
            .RequireAuthorization("ManagePlatform");
        platform.MapPut("/title", (Guid videoId, RenameCompanyVideoRequest request, PlatformDbContext db, CancellationToken token) =>
            RenameAsync(db, videoId, null, request.Title, token)).WithName("RenamePlatformVideo");
        platform.MapPut("/thumbnail", (Guid videoId, HttpContext context, PlatformDbContext db, TimeProvider clock, CancellationToken token) =>
                SetThumbnailAsync(context, db, clock, videoId, null, token))
            .WithMetadata(new RequestSizeLimitAttribute(MaximumThumbnailBytes + 1_048_576))
            .WithMetadata(new RequestFormLimitsAttribute { MultipartBodyLengthLimit = MaximumThumbnailBytes + 1_048_576 })
            .WithName("SetPlatformVideoThumbnail");
        platform.MapDelete("/thumbnail", (Guid videoId, PlatformDbContext db, CancellationToken token) =>
            RemoveThumbnailAsync(db, videoId, null, token)).WithName("RemovePlatformVideoThumbnail");
        platform.MapGet("/thumbnail", (Guid videoId, PlatformDbContext db, HttpContext context, CancellationToken token) =>
            ThumbnailFileAsync(db, context, videoId, token)).WithName("GetPlatformVideoThumbnail");
        platform.MapGet("/captions", (Guid videoId, VideoCaptionReads captions, CancellationToken token) =>
            captions.StateAsync(videoId, token)).WithName("GetPlatformVideoCaptionState");
        // "Legendar este vídeo": to the front of the queue (again, when it already has subtitles)
        platform.MapPost("/captions", async (Guid videoId, CaptionCommands commands, VideoCaptionReads captions, CancellationToken token) =>
                await commands.RequestAsync(videoId, token) ? Results.Ok(await captions.StateAsync(videoId, token)) : Results.NotFound())
            .WithName("RequestPlatformVideoCaptions");
        platform.MapGet("/captions/{language}", (Guid videoId, string language, VideoCaptionReads captions, HttpContext context, CancellationToken token) =>
            CaptionFileAsync(captions, context, videoId, language, token, includeDisabled: true)).WithName("GetPlatformVideoCaptions");
        // turns the subtitles of the video off in the player (the file stays, and can be turned back on)
        platform.MapPut("/captions/disabled", async (Guid videoId, DisableCaptionsRequest request, CaptionCommands commands, VideoCaptionReads captions, CancellationToken token) =>
                await commands.SetDisabledAsync(videoId, request.Disabled, token) ? Results.Ok(await captions.StateAsync(videoId, token)) : Results.NotFound())
            .WithName("DisablePlatformVideoCaptions");

        // "Traduzir para espanhol": the translation of this video to the queue (again, when it has one)
        platform.MapPost("/captions/{language}/translate", async (Guid videoId, string language, CaptionCommands commands, VideoCaptionReads captions, CancellationToken token) =>
                await commands.RequestTranslationAsync(videoId, language, token)
                    ? Results.Ok(await captions.StateAsync(videoId, token))
                    : Denied(StatusCodes.Status400BadRequest, "captions.nothing_to_translate", "Este vídeo ainda não tem legenda em português para traduzir."))
            .WithName("TranslatePlatformVideoCaptions");
        // a corrected .vtt sent by the operation, in any language: shown as it is, and kept by the automatic translation
        platform.MapPut("/captions/{language}", async (Guid videoId, string language, HttpContext context, CaptionCommands commands, VideoCaptionReads captions, CancellationToken token) =>
            {
                if (language != PlatformVideoCaptionEntity.Portuguese && !PlatformVideoCaptionEntity.IsTranslation(language)) return Results.NotFound();
                using var reader = new StreamReader(context.Request.Body);
                var vtt = await reader.ReadToEndAsync(token);
                return await commands.UploadAsync(videoId, language, vtt, token)
                    ? Results.Ok(await captions.StateAsync(videoId, token))
                    : Denied(StatusCodes.Status400BadRequest, "captions.file_invalid", "Envie um arquivo de legenda .vtt com pelo menos uma fala.");
            })
            .WithMetadata(new RequestSizeLimitAttribute(MaximumCaptionBytes))
            .WithName("UploadPlatformVideoCaptions");
        platform.MapPut("/captions/{language}/disabled", async (Guid videoId, string language, DisableCaptionsRequest request, CaptionCommands commands, VideoCaptionReads captions, CancellationToken token) =>
                await commands.SetDisabledAsync(videoId, request.Disabled, token, language) ? Results.Ok(await captions.StateAsync(videoId, token)) : Results.NotFound())
            .WithName("DisablePlatformVideoCaptionsIn");

        // "Dublar em espanhol": the dub of this video to the queue (again, when it has one); spoken from its subtitles in that language
        platform.MapPost("/dubs/{language}", async (Guid videoId, string language, DubRequest? request, DubCommands dubs, VideoCaptionReads captions, CancellationToken token) =>
                await dubs.RequestAsync(videoId, language, request?.Voice, token)
                    ? Results.Ok(await captions.StateAsync(videoId, token))
                    : Denied(StatusCodes.Status400BadRequest, "dubs.nothing_to_speak", "Este vídeo ainda não tem legenda neste idioma para dublar. Traduza a legenda primeiro."))
            .WithName("RequestPlatformVideoDub");
        // "Passar na frente": what this video waits for in the queue (its subtitles, a translation or its dub) goes before everything else
        platform.MapPost("/queue/front", async (Guid videoId, QueueFrontRequest request, CaptionQueue queue, VideoCaptionReads captions, DubQueue dubs, CancellationToken token) =>
            {
                var language = string.IsNullOrWhiteSpace(request.Language) ? PlatformVideoCaptionEntity.Portuguese : request.Language.Trim();
                var moved = request.Dub
                    ? await dubs.PutInFrontAsync(videoId, language, token)
                    : await queue.PutInFrontAsync(videoId, language, token);
                return moved
                    ? Results.Ok(await captions.StateAsync(videoId, token))
                    : Denied(StatusCodes.Status400BadRequest, "queue.not_waiting", "Este item não está esperando na fila.");
            })
            .WithName("PutPlatformVideoInQueueFront");
        // the dubbed sound, for the operation to listen to
        platform.MapGet("/dubs/{language}", async (Guid videoId, string language, DubCommands dubs, IPlatformCourseVideoStorage storage, CancellationToken token) =>
            {
                if (DubLanguages.RenditionOf(language) is not { } rendition || !await dubs.HasAsync(videoId, language, token)) return Results.NotFound();
                var link = await storage.GetPlaybackUrlAsync(videoId, rendition, TimeSpan.FromMinutes(10), token);
                return link is not null ? Results.Redirect(link.AbsoluteUri) : VideoRelay.Serve(storage, videoId, rendition, "audio/mp4", asked: false);
            })
            .WithName("GetPlatformVideoDub");

        // "Traduzir legendas": every video with Portuguese subtitles and no translation yet goes to the queue
        endpoints.MapPost("/api/platform/catalog/captions/translate", async (TranslateCaptionsRequest request, CaptionCommands commands, VideoCaptionReads captions, CancellationToken token) =>
            {
                var asked = await commands.RequestMissingTranslationsAsync(request.Language, token);
                return Results.Ok(new { asked, progress = await captions.ProgressAsync(token) });
            })
            .WithTags("Video details")
            .RequireAuthorization("ManagePlatform")
            .WithName("TranslatePlatformCaptions");

        // every video of the queue with its state and error, for the breakdown of the subtitles panel
        endpoints.MapGet("/api/platform/catalog/captions/videos", (VideoCaptionReads captions, CancellationToken token) =>
                captions.ListAsync(token))
            .WithTags("Video details")
            .RequireAuthorization("ManagePlatform")
            .WithName("ListPlatformVideoCaptions");

        // how far the subtitles of the library are, for the panel of the video library
        endpoints.MapGet("/api/platform/catalog/captions/progress", (VideoCaptionReads captions, CancellationToken token) =>
                captions.ProgressAsync(token))
            .WithTags("Video details")
            .RequireAuthorization("ManagePlatform")
            .WithName("GetPlatformCaptionProgress");
        endpoints.MapPut("/api/platform/catalog/captions/paused", async (PauseCaptionsRequest request, CaptionQueue queue, VideoCaptionReads captions, CancellationToken token) =>
            {
                await queue.SetPausedAsync(request.Paused, token);
                return Results.Ok(await captions.ProgressAsync(token));
            })
            .WithTags("Video details")
            .RequireAuthorization("ManagePlatform")
            .WithName("PausePlatformCaptions");

        var company = endpoints.MapGroup("/api/admin/company-videos/{videoId:guid}")
            .WithTags("Video details")
            .RequireAuthorization("ManageCompany");
        company.MapPut("/thumbnail", (Guid videoId, HttpContext context, ITenantContext tenant, PlatformDbContext db, TimeProvider clock, CancellationToken token) =>
                tenant.CurrentTenantId is { IsEmpty: false } id ? SetThumbnailAsync(context, db, clock, videoId, id.Value, token) : Task.FromResult(NoCompany()))
            .WithMetadata(new RequestSizeLimitAttribute(MaximumThumbnailBytes + 1_048_576))
            .WithMetadata(new RequestFormLimitsAttribute { MultipartBodyLengthLimit = MaximumThumbnailBytes + 1_048_576 })
            .WithName("SetCompanyVideoThumbnail");
        company.MapDelete("/thumbnail", (Guid videoId, ITenantContext tenant, PlatformDbContext db, CancellationToken token) =>
                tenant.CurrentTenantId is { IsEmpty: false } id ? RemoveThumbnailAsync(db, videoId, id.Value, token) : Task.FromResult(NoCompany()))
            .WithName("RemoveCompanyVideoThumbnail");

        // the picture of a video the company can use, the way its cards and its editor ask for it
        endpoints.MapGet("/api/admin/training-editor/videos/{videoId:guid}/thumbnail", async (
                Guid videoId, SipatOnline.BuildingBlocks.Application.IUseCase<SipatOnline.Learning.Application.Programs.BlockedVideosQuery, IReadOnlySet<Guid>> plan, PlatformDbContext db, HttpContext context, CancellationToken token) =>
                (await plan.HandleAsync(new SipatOnline.Learning.Application.Programs.BlockedVideosQuery(), token)).Value.Contains(videoId) ? Results.NotFound() : await ThumbnailFileAsync(db, context, videoId, token))
            .WithTags("Video details")
            .RequireAuthorization("ManageUnits")
            .WithName("GetCompanyVideoThumbnail");

        return endpoints;
    }

    /// <summary>A video of the operation (<paramref name="owner"/> null, any video) or of one company (its own only).</summary>
    private static Task<PlatformCourseVideoEntity?> FindVideoAsync(PlatformDbContext db, Guid videoId, Guid? owner, CancellationToken token) =>
        db.PlatformCourseVideos.SingleOrDefaultAsync(video => video.Id == videoId && (owner == null || video.OwnerTenantId == owner), token);

    private static async Task<IResult> RenameAsync(PlatformDbContext db, Guid videoId, Guid? owner, string? title, CancellationToken token)
    {
        var video = await FindVideoAsync(db, videoId, owner, token);
        if (video is null) return Results.NotFound();
        var name = title?.Trim();
        if (string.IsNullOrWhiteSpace(name) || name.Length > 200)
            return Denied(StatusCodes.Status400BadRequest, "company_videos.title_invalid", "O nome do vídeo deve ter entre 1 e 200 caracteres.");
        video.Title = name;
        await db.SaveChangesAsync(token);
        return Results.NoContent();
    }

    private static async Task<IResult> SetThumbnailAsync(HttpContext context, PlatformDbContext db, TimeProvider clock, Guid videoId, Guid? owner, CancellationToken token)
    {
        var video = await FindVideoAsync(db, videoId, owner, token);
        if (video is null) return Results.NotFound();
        var form = await context.Request.ReadFormAsync(token);
        var file = form.Files.GetFile("image");
        if (file is null || file.Length is < 1 or > MaximumThumbnailBytes)
            return Denied(StatusCodes.Status400BadRequest, "video.thumbnail_size_invalid", "Escolha uma imagem de até 2 MB.");
        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, token);
        var data = buffer.ToArray();
        // the type is read from the image itself, not from what the sender says it is
        var contentType = new[] { "image/png", "image/jpeg", "image/webp" }.FirstOrDefault(type => CoverImageRules.HasSignature(data, type));
        if (contentType is null)
            return Denied(StatusCodes.Status400BadRequest, "video.thumbnail_content_invalid", "Envie uma imagem PNG, JPEG ou WebP.");
        var stored = await db.PlatformVideoThumbnails.SingleOrDefaultAsync(item => item.VideoId == videoId, token);
        if (stored is null) db.PlatformVideoThumbnails.Add(new PlatformVideoThumbnailEntity { VideoId = videoId, Data = data });
        else stored.Data = data;
        video.ThumbnailContentType = contentType;
        video.ThumbnailUpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(token);
        return Results.Ok(new { thumbnailUrl = $"/api/platform/catalog/videos/{videoId:D}/thumbnail?v={video.ThumbnailUpdatedAt.Value.ToUnixTimeMilliseconds()}" });
    }

    private static async Task<IResult> RemoveThumbnailAsync(PlatformDbContext db, Guid videoId, Guid? owner, CancellationToken token)
    {
        var video = await FindVideoAsync(db, videoId, owner, token);
        if (video is null) return Results.NotFound();
        await db.PlatformVideoThumbnails.Where(item => item.VideoId == videoId).ExecuteDeleteAsync(token);
        video.ThumbnailContentType = null;
        video.ThumbnailUpdatedAt = null;
        await db.SaveChangesAsync(token);
        return Results.NoContent();
    }

    /// <summary>The WebVTT of a video in one language; 404 while it has none (not made yet, or nobody speaks in it).</summary>
    internal static async Task<IResult> CaptionFileAsync(
        VideoCaptionReads captions, HttpContext context, Guid videoId, string language, CancellationToken token, bool includeDisabled = false)
    {
        var vtt = await captions.VttAsync(videoId, language, token, includeDisabled);
        if (string.IsNullOrEmpty(vtt)) return Results.NotFound();
        context.Response.Headers.CacheControl = "private, max-age=300";
        context.Response.Headers.XContentTypeOptions = "nosniff";
        return Results.Text(vtt, "text/vtt; charset=utf-8");
    }

    private static async Task<IResult> ThumbnailFileAsync(PlatformDbContext db, HttpContext context, Guid videoId, CancellationToken token)
    {
        var found = await (from video in db.PlatformCourseVideos.AsNoTracking()
                           join thumbnail in db.PlatformVideoThumbnails.AsNoTracking() on video.Id equals thumbnail.VideoId
                           where video.Id == videoId && video.ThumbnailContentType != null
                           select new { thumbnail.Data, video.ThumbnailContentType }).SingleOrDefaultAsync(token);
        if (found is null) return Results.NotFound();
        // the address changes with the picture (?v=), so it can be kept
        context.Response.Headers.CacheControl = "private, max-age=31536000, immutable";
        context.Response.Headers.XContentTypeOptions = "nosniff";
        return new LightPicture(found.Data, found.ThumbnailContentType!, LightPicture.CoverWidth);
    }
}

public sealed record PauseCaptionsRequest(bool Paused);

public sealed record DisableCaptionsRequest(bool Disabled);

/// <summary>The voice of a dub: "female" (the usual) or "male".</summary>
public sealed record DubRequest(string? Voice);

/// <summary>What goes to the front of the queue: the dub (<paramref name="Dub"/>) or the subtitles in <paramref name="Language"/> (Portuguese when empty).</summary>
public sealed record QueueFrontRequest(string? Language, bool Dub);

public sealed record TranslateCaptionsRequest(string Language);
