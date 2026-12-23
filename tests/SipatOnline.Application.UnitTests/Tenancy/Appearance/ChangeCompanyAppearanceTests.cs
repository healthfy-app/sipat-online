using System.Security.Cryptography;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Appearance;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Domain.Appearance;

namespace SipatOnline.Application.UnitTests.Tenancy.Appearance;

public sealed class ChangeCompanyAppearanceTests
{
    private const string SavedLogo = "/api/tenant/logo/donima?v=0123456789abcdef";

    private const string SavedBanner = "fedcba9876543210";

    // what the fake validator is asked about: it decides, not the bytes
    private static readonly byte[] Logo = [137, 80, 78, 71, 13, 10, 26, 10, 0, 0, 0, 13, 73, 72, 68, 82];

    // the shortest banner the portal recognizes as a PNG
    private static readonly byte[] Banner = [137, 80, 78, 71, 13, 10, 26, 10, 0, 0, 0, 0, 0, 0, 0, 0];

    private static readonly CompanyAppearance Company = new(CompanyScene.CompanyId, "donima", "Dônima", SavedLogo, null, false, SavedBanner);

    private readonly List<string> journal = [];

    private FakeCompanyAppearanceStore? store;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Without_a_company_or_someone_to_name_it_is_forbidden(bool companyWithoutName)
    {
        var result = await Change(Command(), inCompany: companyWithoutName,
            actor: companyWithoutName ? FakeCurrentActor.NamelessOperator : FakeCurrentActor.Administrator);

        Refused.With(result, "tenant.appearance.forbidden", ErrorKind.Forbidden);
        Assert.Empty(journal);
    }

    [Theory]
    [InlineData("logo e remoção juntas", "tenant.appearance.logo_conflict", ErrorKind.Validation)]
    [InlineData("logo longa demais em base64", "tenant.appearance.logo_too_large", ErrorKind.TooLarge)]
    [InlineData("logo que não é base64", "tenant.appearance.logo_unreadable", ErrorKind.Validation)]
    [InlineData("logo acima do limite", "tenant.appearance.logo_too_large", ErrorKind.TooLarge)]
    [InlineData("logo que não é um PNG aceito", "tenant.appearance.logo_invalid", ErrorKind.Validation)]
    [InlineData("banner e remoção juntos", "tenant.appearance.banner_conflict", ErrorKind.Validation)]
    [InlineData("banner que não é base64", "tenant.appearance.banner_unreadable", ErrorKind.Validation)]
    [InlineData("banner acima do limite", "tenant.appearance.banner_too_large", ErrorKind.TooLarge)]
    [InlineData("banner que não é imagem", "tenant.appearance.banner_invalid", ErrorKind.Validation)]
    [InlineData("cor fora do formato", "tenant.brand_color.invalid", ErrorKind.Validation)]
    [InlineData("a logo é vista antes do banner", "tenant.appearance.logo_unreadable", ErrorKind.Validation)]
    [InlineData("as imagens são vistas antes da empresa", "tenant.appearance.banner_invalid", ErrorKind.Validation)]
    public async Task Each_refusal_comes_in_its_order_and_saves_nothing(string situation, string code, ErrorKind kind)
    {
        var (command, logoIsValid, companies) = Situation(situation);

        Refused.With(await Change(command, logoIsValid: logoIsValid, companies: companies), code, kind);
        Assert.Empty(journal);
    }

    [Fact]
    public async Task A_company_that_is_not_there_or_is_off_is_not_found()
    {
        Refused.With(await Change(Command(), companies: []), "tenant.appearance.not_found", ErrorKind.NotFound);
        Assert.Empty(journal);
    }

    [Fact]
    public async Task A_new_logo_gets_the_address_of_its_hash_and_its_record_is_kept_with_it()
    {
        var result = await Change(Command(logo: Convert.ToBase64String(Logo)));

        Assert.True(result.IsSuccess);
        var hash = Convert.ToHexString(SHA256.HashData(Logo)).ToLowerInvariant()[..16];
        Assert.Equal($"/api/tenant/logo/donima?v={hash}", result.Value.LogoReference);
        Assert.Equal(new[] { "begin", "save", "audit:tenant.appearance.updated", "commit" }, journal);
        var saved = Assert.Single(store!.Saved);
        Assert.Equal((true, false), (saved.ReplaceLogo, saved.ReplaceBanner));
        Assert.Equal(Logo, saved.Logo);
        Assert.Equal(("#123456", "#FFFFFF"), (saved.PrimaryColor, saved.SecondaryColor));
    }

    [Fact]
    public async Task Removing_the_logo_takes_its_address_away()
    {
        var result = await Change(Command(removeLogo: true));

        Assert.Null(result.Value.LogoReference);
        var saved = Assert.Single(store!.Saved);
        Assert.Equal((true, (byte[]?)null, (string?)null), (saved.ReplaceLogo, saved.Logo, saved.LogoReference));
    }

    [Fact]
    public async Task Sending_no_logo_keeps_the_one_there_is()
    {
        var result = await Change(Command());

        Assert.Equal(SavedLogo, result.Value.LogoReference);
        Assert.False(Assert.Single(store!.Saved).ReplaceLogo);
    }

    [Fact]
    public async Task A_new_banner_gets_its_address_and_its_kind_of_picture()
    {
        var result = await Change(Command(banner: Convert.ToBase64String(Banner)));

        // a new banner of the same size has another address too
        Assert.Equal($"/api/tenant/banner/donima?v={Convert.ToHexString(SHA256.HashData(Banner)).ToLowerInvariant()[..16]}", result.Value.BannerReference);
        var saved = Assert.Single(store!.Saved);
        Assert.Equal((true, "image/png"), (saved.ReplaceBanner, saved.BannerContentType));
    }

    [Fact]
    public async Task Removing_the_banner_takes_its_address_away()
    {
        var result = await Change(Command(removeBanner: true));

        Assert.Null(result.Value.BannerReference);
        var saved = Assert.Single(store!.Saved);
        Assert.Equal((true, (byte[]?)null), (saved.ReplaceBanner, saved.Banner));
    }

    [Fact]
    public async Task The_banner_left_alone_keeps_its_address()
    {
        var result = await Change(Command());

        Assert.Equal($"/api/tenant/banner/donima?v={SavedBanner}", result.Value.BannerReference);
        Assert.True(result.Value.Avatar3d);
    }

    private static (ChangeCompanyAppearanceCommand Command, bool LogoIsValid, CompanyAppearance[]? Companies) Situation(string situation) =>
        situation switch
        {
            "logo e remoção juntas" => (Command(logo: Convert.ToBase64String(Logo), removeLogo: true), true, null),
            "logo longa demais em base64" => (Command(logo: new string('A', TenantImageLimits.LogoBase64MaximumLength + 4)), true, null),
            "logo que não é base64" => (Command(logo: "not-base64"), true, null),
            "logo acima do limite" => (Command(logo: Convert.ToBase64String(new byte[TenantImageLimits.LogoMaximumBytes + 1])), true, null),
            "logo que não é um PNG aceito" => (Command(logo: Convert.ToBase64String(Logo)), false, null),
            "banner e remoção juntos" => (Command(banner: Convert.ToBase64String(Banner), removeBanner: true), true, null),
            "banner que não é base64" => (Command(banner: "not-base64"), true, null),
            "banner acima do limite" => (Command(banner: Convert.ToBase64String(new byte[TenantImageLimits.BannerMaximumBytes + 1])), true, null),
            "banner que não é imagem" => (Command(banner: Convert.ToBase64String(new byte[32])), true, null),
            "cor fora do formato" => (Command(primaryColor: "invalid"), true, null),
            "a logo é vista antes do banner" => (Command(logo: "not-base64", banner: "not-base64"), true, null),
            "as imagens são vistas antes da empresa" => (Command(banner: Convert.ToBase64String(new byte[32])), true, []),
            _ => throw new ArgumentOutOfRangeException(nameof(situation), situation, "Every situation has its command.")
        };

    private static ChangeCompanyAppearanceCommand Command(
        string primaryColor = "#123456", string? logo = null, bool removeLogo = false, string? banner = null, bool removeBanner = false) =>
        new(primaryColor, "#FFFFFF", logo, removeLogo, banner, removeBanner);

    private Task<Result<TenantBrandingResponse>> Change(
        ChangeCompanyAppearanceCommand command,
        bool inCompany = true,
        FakeCurrentActor? actor = null,
        bool logoIsValid = true,
        CompanyAppearance[]? companies = null)
    {
        store = new FakeCompanyAppearanceStore(journal, companies ?? [Company]);
        var (asking, context) = (actor ?? FakeCurrentActor.Administrator, new FakeTenantContext(inCompany ? CompanyScene.CompanyId : null));
        var useCase = new ChangeCompanyAppearance(context, asking, store, new FakeLogoValidator(logoIsValid),
            new AuditedChange(new FakeUnitOfWork(journal), new FakeAuditTrail(journal)), new AuditLines(asking, context, new FixedClock(CompanyScene.Now)));
        return useCase.HandleAsync(command, CancellationToken.None);
    }
}
