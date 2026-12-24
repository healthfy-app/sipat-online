using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Learning.Certificates;

/// <summary>The pictures a company puts on its certificates, sent by its administrator and kept in the database.</summary>
public sealed class CertificateTemplateApiTests
{
    private const string Template = "/api/tenant/certificate-template";

    private static readonly byte[] Cover = PngPicture.Noise(60, 20);
    private static readonly byte[] Emblem = PngPicture.Noise(24, 24);

    [DockerFact]
    public async Task Two_people_who_change_different_places_at_once_both_keep_their_picture()
    {
        await using var server = await TrainingAudienceScenario.StartAsync();
        await using var company = await server.OtherCompanyAsync("certificado", "Certificado");
        var tenant = company.TenantId;

        await InLine.RunAsync(server.Factory, $"""SELECT 1 FROM tenancy."Tenants" WHERE "Id" = {tenant} FOR NO KEY UPDATE""",
            () => Save(company, new { coverBase64 = Convert.ToBase64String(Cover) }),
            () => Save(company, new { emblemBase64 = Convert.ToBase64String(Emblem) }));

        var kept = await company.Get(Template);
        Assert.Equal(Cover, await Picture(company, kept, "coverReference"));
        Assert.Equal(Emblem, await Picture(company, kept, "emblemReference"));
        Assert.Null(kept.GetProperty("footerReference").GetString());
        Assert.Equal(["capa enviada", "emblema enviado"], await HistoryAsync(company));
    }

    [DockerFact]
    public async Task Taking_every_picture_out_gives_the_standard_certificate_back_and_is_told_once()
    {
        await using var server = await TrainingAudienceScenario.StartAsync();
        await using var company = await server.OtherCompanyAsync("certificado", "Certificado");
        await Save(company, new { coverBase64 = Convert.ToBase64String(Cover), footerBase64 = Convert.ToBase64String(Emblem) });

        for (var time = 0; time < 2; time++)
        {
            var left = await Save(company, new { removeCover = true, removeFooter = true });
            Assert.All(["coverReference", "emblemReference", "footerReference"], place => Assert.Null(left.GetProperty(place).GetString()));
        }

        Assert.Null(await CatalogCalls.QueryAsync(company,
            db => db.Tenants.Where(item => item.Id == company.TenantId).Select(item => item.CertificateTemplateId).SingleAsync()));
        Assert.Equal(["capa enviada, rodapé enviado", "capa removida, rodapé removido"], await HistoryAsync(company));
    }

    private static Task<JsonElement> Save(TrainingAudienceScenario company, object pictures) => company.Send(HttpMethod.Put, Template, pictures);

    private static async Task<byte[]> Picture(TrainingAudienceScenario company, JsonElement template, string place) =>
        await company.Admin.GetByteArrayAsync(template.GetProperty(place).GetString());

    private static Task<string[]> HistoryAsync(TrainingAudienceScenario company) => CatalogCalls.QueryAsync(company,
        db => db.AuditEntries.Where(item => item.TenantId == company.TenantId && item.Action == "tenant.certificate_template.updated")
            .OrderBy(item => item.OccurredAt).Select(item => item.Detail!).ToArrayAsync());
}
