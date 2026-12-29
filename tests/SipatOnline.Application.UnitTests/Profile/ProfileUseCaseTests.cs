using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Profile;
using SipatOnline.Identity.Domain.Profile;

namespace SipatOnline.Application.UnitTests.Profile;

/// <summary>One's own profile, the character that stands for them, and what the platform keeps about them.</summary>
public sealed class ProfileUseCaseTests
{
    private const string Look = "v2-0009723323000j40g0033000040002210001";

    [Fact]
    public async Task Without_a_session_there_is_no_profile()
    {
        var world = new ProfileWorld(CompanyReach.Collaborator) { UserId = null };

        var result = await world.GetMine.HandleAsync(new GetMyProfileQuery(), CancellationToken.None);

        Assert.Equal(("identity.session.none", ErrorKind.Unauthorized), (result.Error.Code, result.Error.Kind));
    }

    [Fact]
    public async Task An_account_that_is_gone_has_no_profile()
    {
        var world = new ProfileWorld(CompanyReach.Collaborator);

        var result = await world.GetMine.HandleAsync(new GetMyProfileQuery(), CancellationToken.None);

        Assert.Equal("identity.session.none", result.Error.Code);
    }

    [Fact]
    public async Task The_profile_is_the_one_of_whoever_is_signed_in()
    {
        var mine = new MyProfile(Guid.NewGuid(), "Ana", "ana", null, null, null, null, null, "Empresa", null, []);
        var world = new ProfileWorld(CompanyReach.Collaborator) { Profile = mine };

        var result = await world.GetMine.HandleAsync(new GetMyProfileQuery(), CancellationToken.None);

        Assert.Same(mine, result.Value);
    }

    [Theory]
    [InlineData("v2-0007102000000p3050010000000000010001", true)]
    [InlineData("v2-0007102000000p30500100000000000100010a", true)]
    [InlineData("v2-000710200", false)]
    [InlineData("v2-0007102000000P3050010000000000010001", false)]
    [InlineData("v2-0007102000000p305001000000000001000-", false)]
    [InlineData("v2-0007102000000p3050010000000000010001\n", false)]
    [InlineData("v3-0007102000000p3050010000000000010001", false)]
    [InlineData("homem-fabrica-01-claro", true)]
    [InlineData("mulher-crespo-puff-escritorio-05-retinto-cabelo-castanho-escuro", true)]
    [InlineData("sem-genero-fabrica-02-claro-moreno-cabelo-preto", true)]
    [InlineData("homem-crespo-escritorio-04-escuro", true)]
    [InlineData("homem-fabrica-01-claro-cabelo-ruivo", false)]
    [InlineData("Homem-fabrica-01-claro", false)]
    [InlineData("homem-fabrica-01-claro ", false)]
    [InlineData("homem-praia-01-claro", false)]
    [InlineData("homem-fabrica-06-claro", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Only_the_name_of_a_character_is_a_look(string? look, bool isLook) =>
        Assert.Equal(isLook, AvatarLooks.IsLook(look));

    [Fact]
    public async Task A_look_that_is_no_character_is_refused_before_the_pace()
    {
        var world = new ProfileWorld(CompanyReach.Collaborator) { MayChangeNow = false };

        var result = await world.SaveAvatar.HandleAsync(new SaveProfileAvatarCommand("dragao"), CancellationToken.None);

        Assert.Equal(
            ("avatar.invalid", "Escolha um dos personagens da lista.", ErrorKind.Validation),
            (result.Error.Code, result.Error.Message, result.Error.Kind));
    }

    [Fact]
    public async Task Too_many_changes_of_character_wait_a_minute()
    {
        var world = new ProfileWorld(CompanyReach.Collaborator) { MayChangeNow = false };

        var result = await world.SaveAvatar.HandleAsync(new SaveProfileAvatarCommand(Look), CancellationToken.None);

        Assert.Equal(
            ("avatar.too_fast", "Muitas trocas em pouco tempo. Espere um minuto.", ErrorKind.TooManyRequests),
            (result.Error.Code, result.Error.Message, result.Error.Kind));
        Assert.Empty(world.Steps);
    }

    [Fact]
    public async Task Without_a_session_the_character_is_not_changed()
    {
        var world = new ProfileWorld(CompanyReach.Collaborator) { UserId = null };

        var result = await world.SaveAvatar.HandleAsync(new SaveProfileAvatarCommand(Look), CancellationToken.None);

        Assert.Equal(
            ("avatar.forbidden", "Entre de novo para trocar o avatar.", ErrorKind.Forbidden),
            (result.Error.Code, result.Error.Message, result.Error.Kind));
    }

    [Fact]
    public async Task An_account_that_is_gone_does_not_change_its_character()
    {
        var world = new ProfileWorld(CompanyReach.Collaborator);
        world.Store.Accounts.Clear();

        var result = await world.SaveAvatar.HandleAsync(new SaveProfileAvatarCommand(Look), CancellationToken.None);

        Assert.Equal("avatar.forbidden", result.Error.Code);
        Assert.Empty(world.Steps);
    }

    [Fact]
    public async Task The_character_is_kept_in_the_company_of_the_account_and_not_written_down()
    {
        var world = new ProfileWorld(CompanyReach.Collaborator);

        var result = await world.SaveAvatar.HandleAsync(new SaveProfileAvatarCommand(Look), CancellationToken.None);

        Assert.Equal(Look, result.Value);
        var kept = Assert.Single(world.Store.KeptAvatars);
        Assert.Equal((world.Me, world.CurrentTenantId, Look), (kept.UserId, kept.TenantId, kept.Look));
        Assert.Empty(world.Audit);
        Assert.Equal(["keep"], world.Steps);
    }

    [Fact]
    public async Task Reading_one_s_data_is_written_down()
    {
        var world = new ProfileWorld(CompanyReach.Collaborator) { Data = ProfileWorld.SomeData() };

        var result = await world.GetData.HandleAsync(new GetPersonalDataQuery(), CancellationToken.None);

        Assert.Same(world.Data, result.Value);
        Assert.NotNull(world.DataAskedAt);
        var line = Assert.Single(world.Audit);
        Assert.Equal((ProfileAuditActions.DataExported, world.Me.ToString("D")), (line.Action, line.SubjectId));
        Assert.Equal(["audit", "commit"], world.Steps);
    }

    [Fact]
    public async Task An_account_that_is_gone_has_no_data_and_nothing_is_written()
    {
        var world = new ProfileWorld(CompanyReach.Collaborator);

        var result = await world.GetData.HandleAsync(new GetPersonalDataQuery(), CancellationToken.None);

        Assert.Equal(("identity.session.none", ErrorKind.Unauthorized), (result.Error.Code, result.Error.Kind));
        Assert.Empty(world.Steps);
    }

    [Fact]
    public async Task Without_a_session_no_data_is_read()
    {
        var world = new ProfileWorld(CompanyReach.Collaborator) { UserId = null, Data = ProfileWorld.SomeData() };

        var result = await world.GetData.HandleAsync(new GetPersonalDataQuery(), CancellationToken.None);

        Assert.Equal("identity.session.none", result.Error.Code);
        Assert.Null(world.DataAskedAt);
    }

    [Fact]
    public async Task The_document_is_made_of_the_same_data_and_written_down_once()
    {
        var world = new ProfileWorld(CompanyReach.Collaborator) { Data = ProfileWorld.SomeData() };

        var result = await world.GetDocument.HandleAsync(new GetPersonalDataDocumentQuery(), CancellationToken.None);

        Assert.Same(world.Document, result.Value);
        Assert.Same(world.Data, world.Rendered);
        Assert.Equal(["audit", "commit"], world.Steps);
    }

    [Fact]
    public async Task No_document_is_made_for_an_account_that_is_gone()
    {
        var world = new ProfileWorld(CompanyReach.Collaborator);

        var result = await world.GetDocument.HandleAsync(new GetPersonalDataDocumentQuery(), CancellationToken.None);

        Assert.Equal("identity.session.none", result.Error.Code);
        Assert.Null(world.Rendered);
    }
}
