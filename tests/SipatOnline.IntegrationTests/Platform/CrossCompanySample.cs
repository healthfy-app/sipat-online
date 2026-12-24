using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure.Persistence.Learning.Certificates;
using SipatOnline.Infrastructure.Persistence.Learning.Videos;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Learning.Domain.Certificates;
using static SipatOnline.IntegrationTests.Platform.CrossCompanyIds;
using static SipatOnline.IntegrationTests.Support.CatalogCalls;

namespace SipatOnline.IntegrationTests.Platform;

/// <summary>
/// What company B has for the probe to ask for: people, a training out with its days, a draw at half, a certificate, the
/// picture of its certificates and a video of its own. What B writes in each carries the marker.
/// </summary>
internal static class CrossCompanySample
{
    public static async Task<CrossCompanyIds> FillAsync(TrainingAudienceScenario b)
    {
        var unit = await b.UnitAsync("SONDA-B Unidade");
        var sector = await b.SectorAsync("SONDA-B Setor");
        var person = await b.PersonAsync("sonda-b-pessoa", unit, sector);
        var training = Id(await b.CreateAsync("SONDA-B Treinamento", new { targets = TrainingAudienceScenario.Targets([]) }));
        await b.PlanAsync(training, 2, "SONDA-B Dia");
        await b.LaunchAsync(training);
        await b.StartWatchingAsync("sonda-b-pessoa", training);
        var (track, lesson) = await b.FirstLessonAsync(training);
        return new CrossCompanyIds(new Dictionary<string, Guid>(StringComparer.Ordinal)
        {
            [Company] = b.TenantId,
            [Unit] = unit,
            [Sector] = sector,
            [Person] = person,
            [Training] = training,
            [Course] = await CourseOfAsync(b, training),
            [Day] = Id((await b.Get($"/api/admin/sipats/{training}/plan"))[0]),
            [Track] = track,
            [Lesson] = lesson,
            [Video] = await VideoAsync(b),
            [Draw] = await DrawAsync(b, training),
            [Certificate] = await CertificateAsync(b, person, training),
            [Template] = await TemplateAsync(b)
        });
    }

    /// <summary>The draw is of whoever has it on: with it off, a refusal would say so before saying whose the draw is.</summary>
    public static Task TurnDrawsOnAsync(TrainingAudienceScenario anyone) =>
        QueryAsync(anyone, db => db.Tenants.ExecuteUpdateAsync(set => set.SetProperty(company => company.DrawEnabled, true)));

    /// <summary>Started and not told yet, with the photo of its prize.</summary>
    private static async Task<Guid> DrawAsync(TrainingAudienceScenario b, Guid training) => Id(await b.Send(HttpMethod.Post, "/api/admin/draws", new
    {
        sipatEventId = training,
        mode = "Company",
        rule = "Everyone",
        chances = "One",
        prizeNames = new[] { "SONDA-B Prêmio" },
        prizePhotos = new[] { Convert.ToBase64String(PngPicture.Noise(20, 20)) }
    }, HttpStatusCode.Created));

    /// <summary>A video B sent, with its picture.</summary>
    private static async Task<Guid> VideoAsync(TrainingAudienceScenario b)
    {
        var id = await AddVideoAsync(b, owner: b.TenantId);
        await QueryAsync(b, async db =>
        {
            db.PlatformVideoThumbnails.Add(new PlatformVideoThumbnailEntity { VideoId = id, Data = PngPicture.Noise(20, 20) });
            await db.SaveChangesAsync();
            return await db.PlatformCourseVideos.Where(video => video.Id == id).ExecuteUpdateAsync(set => set
                .SetProperty(video => video.Title, "SONDA-B Vídeo")
                .SetProperty(video => video.ThumbnailContentType, "image/png")
                .SetProperty(video => video.ThumbnailUpdatedAt, DateTimeOffset.UtcNow));
        });
        return id;
    }

    private static async Task<Guid> CertificateAsync(TrainingAudienceScenario b, Guid person, Guid training)
    {
        var now = DateTimeOffset.UtcNow;
        var given = new ParticipationCertificate(Guid.NewGuid(), b.TenantId, person, training, "SONDA-B Pessoa", "SONDA-B Empresa", "SONDA-B Treinamento",
            now, now.AddDays(1), 60000, now, false, string.Empty);
        await QueryAsync(b, db =>
        {
            db.ParticipationCertificates.Add(new ParticipationCertificateEntity
            {
                Id = given.Id,
                TenantId = b.TenantId,
                ParticipantId = person,
                SipatEventId = training,
                EventTitle = given.EventTitle,
                IssuedAt = now,
                SnapshotJson = JsonSerializer.Serialize(given)
            });
            return db.SaveChangesAsync();
        });
        return given.Id;
    }

    private static async Task<Guid> TemplateAsync(TrainingAudienceScenario b)
    {
        await b.Send(HttpMethod.Put, "/api/tenant/certificate-template", new { coverBase64 = Convert.ToBase64String(PngPicture.Noise(60, 20)) });
        return await QueryAsync(b, db => db.Tenants.Where(company => company.Id == b.TenantId).Select(company => company.CertificateTemplateId!.Value).SingleAsync());
    }
}
