using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Learning.Fakes.Certificates;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain.Plans;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Certificates.Pictures;
using SipatOnline.Learning.Application.Reach;

namespace SipatOnline.Application.UnitTests.Learning.Certificates;

public sealed class SetCertificateLogoTests
{
    private static readonly Guid Company = Guid.NewGuid();
    private static readonly byte[] Png = [1, 2, 3];
    private readonly List<string> journal = [];

    [Fact]
    public async Task Keeps_the_logo_and_the_audit_line_in_one_transaction()
    {
        var logos = new FakeCertificateLogos(journal);

        var set = await Set(logos).HandleAsync(new(Company, Png, "image/png"), CancellationToken.None);

        Assert.True(set.Value.Configured);
        Assert.Equal(Png, logos.Logo);
        Assert.Equal(["begin", "logo", "audit:learning.certificate.logo.updated", "commit"], journal);
    }

    [Fact]
    public async Task Refuses_in_the_order_of_the_checks()
    {
        var logos = new FakeCertificateLogos(journal, takesPictures: false);

        // whoever asks, the company, its plan, then the size and the picture
        Assert.Equal(LearningErrors.OperationOnly, await Refusal(logos, new(Guid.NewGuid(), null, null), actor: FakeCurrentActor.Administrator, plan: CompanyPlan.Bronze));
        Assert.Equal(LearningErrors.CompanyNotFound, await Refusal(logos, new(Guid.NewGuid(), null, null), plan: CompanyPlan.Bronze));
        Assert.Equal(CertificateLogoErrors.PlanRequired, await Refusal(logos, new(Company, null, null), plan: CompanyPlan.Bronze));
        Assert.Equal(CertificateLogoErrors.TooLarge, await Refusal(logos, new(Company, null, null)));
        Assert.Equal(CertificateLogoErrors.Invalid, await Refusal(logos, new(Company, Png, "text/plain")));

        Assert.Empty(journal);
        Assert.Null(logos.Logo);
    }

    [Fact]
    public async Task The_operation_sees_what_it_set()
    {
        var logos = new FakeCertificateLogos(journal);
        var access = Access(FakeCurrentActor.Operator);
        Assert.False((await new GetCertificateLogoStatus(access, logos).HandleAsync(new(Company), CancellationToken.None)).Value.Configured);
        Assert.Equal(CertificateLogoErrors.NotSent, (await new GetCompanyCertificateLogo(access, logos).HandleAsync(new(Company), CancellationToken.None)).Error);

        await Set(logos).HandleAsync(new(Company, Png, "image/png"), CancellationToken.None);

        Assert.True((await new GetCertificateLogoStatus(access, logos).HandleAsync(new(Company), CancellationToken.None)).Value.Configured);
        Assert.Equal(Png, (await new GetCompanyCertificateLogo(access, logos).HandleAsync(new(Company), CancellationToken.None)).Value);
    }

    private async Task<BuildingBlocks.Domain.DomainError> Refusal(FakeCertificateLogos logos, SetCertificateLogoCommand command,
        FakeCurrentActor? actor = null, CompanyPlan plan = CompanyPlan.Diamante) =>
        (await Set(logos, actor, plan).HandleAsync(command, CancellationToken.None)).Error;

    private SetCertificateLogo Set(FakeCertificateLogos logos, FakeCurrentActor? actor = null, CompanyPlan plan = CompanyPlan.Diamante)
    {
        actor ??= FakeCurrentActor.Operator;
        return new(Access(actor), new FakeCompanyPlans(plan), logos, logos, new AuditedChange(new FakeUnitOfWork(journal), new FakeAuditTrail(journal)),
            new AuditLines(actor, new FakeTenantContext(null), new FixedClock(DateTimeOffset.UnixEpoch)));
    }

    private static CompanyLearningAccess Access(FakeCurrentActor actor) => new(new FakeCompanyDirectory((Company, "Empresa Cedro")), actor, new FakeTenantContext(null));
}
