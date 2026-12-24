using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Learning.Fakes.Certificates;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Domain.Plans;
using SipatOnline.Learning.Application.Certificates.Pictures;
using SipatOnline.Learning.Application.Certificates.Templates;
using SipatOnline.Learning.Domain.Certificates;

namespace SipatOnline.Application.UnitTests.Learning.Certificates;

/// <summary>A company on Ouro changes the pictures of its certificates, place by place.</summary>
public sealed class SaveCertificateTemplateTests
{
    private static readonly SentPicture Nothing = new(null, false);
    private static readonly SentPicture Removed = new(null, true);
    private static readonly SentPicture Sent = new(Convert.ToBase64String([9]), false);
    private static readonly CertificateTemplate Before = new(Picture(1), Picture(2), null);

    private readonly List<string> journal = [];
    private readonly FakeAuditTrail audit;
    private readonly FakeCertificateTemplates templates;

    public SaveCertificateTemplateTests()
    {
        audit = new FakeAuditTrail(journal);
        templates = new FakeCertificateTemplates(journal) { Current = new StoredCertificateTemplate(Guid.NewGuid(), Before) };
    }

    [Fact]
    public async Task Each_place_takes_what_was_sent_loses_what_was_removed_and_keeps_the_rest()
    {
        var pictures = (await SaveAsync(new(Nothing, Removed, Sent))).Value.Template!.Pictures;

        Assert.Equal((Before.Cover, null, (byte)9), (pictures.Cover, pictures.Emblem, pictures.Footer!.Data[0]));
        Assert.Equal(["begin", "template:held", "template", "audit:tenant.certificate_template.updated", "commit"], journal);
        Assert.Equal("emblema removido, rodapé enviado", Assert.Single(audit.Records).Detail);
    }

    [Fact]
    public async Task With_every_picture_taken_out_there_is_no_template()
    {
        Assert.Null((await SaveAsync(new(Removed, Removed, Nothing))).Value.Template);
        Assert.Equal("capa removida, emblema removido", Assert.Single(audit.Records).Detail);
    }

    [Fact]
    public async Task Asking_for_what_already_is_makes_no_new_template_and_leaves_no_line()
    {
        var before = templates.Current;

        Assert.Same(before, (await SaveAsync(new(Nothing, Nothing, Nothing))).Value.Template);
        Assert.Same(before, (await SaveAsync(new(Nothing, Nothing, Removed))).Value.Template);
        Assert.Empty(audit.Records);
    }

    [Fact]
    public async Task A_picture_another_person_sent_meanwhile_to_another_place_stays()
    {
        var theirs = Picture(7);
        templates.WhileWaiting = () => templates.Current = new StoredCertificateTemplate(Guid.NewGuid(), Before with { Footer = theirs });

        var pictures = (await SaveAsync(new(Sent, Nothing, Nothing))).Value.Template!.Pictures;

        Assert.Equal(((byte)9, theirs), (pictures.Cover!.Data[0], pictures.Footer));
    }

    [Fact]
    public async Task What_cannot_be_drawn_is_refused_by_its_place_and_nothing_changes()
    {
        var large = new SentPicture(new string('A', 400_000), false);

        Assert.Equal(CertificateTemplateErrors.Both("A capa"), (await SaveAsync(new(Sent with { Remove = true }, Nothing, Nothing))).Error);
        Assert.Equal(CertificateTemplateErrors.TooLarge("O emblema", CertificatePictureLimits.MaximumSmallPictureBytes), (await SaveAsync(new(large, large, Nothing))).Error);
        Assert.Equal(CertificateTemplateErrors.NotAFile("A imagem do rodapé"), (await SaveAsync(new(Nothing, Nothing, new("não é", false)))).Error);
        Assert.Equal(CertificateTemplateErrors.Refused("A capa", "não é uma imagem."), (await SaveAsync(new(Sent, Nothing, Nothing), takesPictures: false)).Error);
        Assert.Empty(journal);
    }

    [Fact]
    public async Task It_is_only_for_a_company_that_is_there_with_a_plan_that_has_it()
    {
        Assert.Equal(CertificateTemplateErrors.CompanyRequired, (await SaveAsync(new(Sent, Nothing, Nothing), company: null)).Error);
        Assert.Equal(CertificateTemplateErrors.NotInPlan, (await SaveAsync(new(Sent, Nothing, Nothing), plan: CompanyPlan.Prata)).Error);
        templates.Active = false;
        Assert.Equal(CertificateTemplateErrors.NotFound, (await SaveAsync(new(Sent, Nothing, Nothing))).Error);
        Assert.Empty(audit.Records);
    }

    private static CertificateLogo Picture(byte content) => new([content], "image/png");

    private Task<Result<CertificateTemplateView>> SaveAsync(SaveCertificateTemplateCommand command, bool takesPictures = true, CompanyPlan plan = CompanyPlan.Ouro) =>
        SaveAsync(command, Guid.NewGuid(), takesPictures, plan);

    private Task<Result<CertificateTemplateView>> SaveAsync(
        SaveCertificateTemplateCommand command, Guid? company, bool takesPictures = true, CompanyPlan plan = CompanyPlan.Ouro)
    {
        var (tenant, logos) = (new FakeTenantContext(company), new FakeCertificateLogos([], takesPictures));
        return new SaveCertificateTemplate(new CertificateTemplateDoor(tenant, new FakeCompanyPlans(plan)), new SentPictures(logos), templates, logos,
            new AuditedChange(new FakeUnitOfWork(journal), audit), new AuditLines(FakeCurrentActor.Administrator, tenant, TimeProvider.System))
            .HandleAsync(command, default);
    }
}
