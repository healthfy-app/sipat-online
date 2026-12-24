using System.Security.Cryptography;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Profile;

namespace SipatOnline.Application.UnitTests.Profile;

/// <summary>The profile picture: kept clean by whoever is signed in, taken down by who moderates them, read within a company.</summary>
public sealed class ProfilePictureUseCaseTests
{
    private static readonly string Picture = Convert.ToBase64String(ProfileWorld.Jpeg());

    [Fact]
    public async Task Without_a_session_the_picture_is_not_changed()
    {
        var world = new ProfileWorld(CompanyReach.Collaborator) { UserId = null };

        var result = await world.SavePicture.HandleAsync(new SaveProfilePictureCommand(Picture), CancellationToken.None);

        Assert.Equal(
            ("picture.change.signed_out", "Entre de novo para trocar a foto.", ErrorKind.Forbidden),
            (result.Error.Code, result.Error.Message, result.Error.Kind));
        Assert.Empty(world.Steps);
    }

    [Fact]
    public async Task Too_many_changes_wait_a_minute_before_the_file_is_read()
    {
        var world = new ProfileWorld(CompanyReach.Collaborator) { MayChangeNow = false };

        var result = await world.SavePicture.HandleAsync(new SaveProfilePictureCommand("isto não é base64"), CancellationToken.None);

        Assert.Equal(("picture.too_fast", ErrorKind.TooManyRequests), (result.Error.Code, result.Error.Kind));
        Assert.Empty(world.Steps);
    }

    [Theory]
    [InlineData("isto não é base64", "picture.unreadable", "O arquivo da foto não é válido.")]
    [InlineData("AAAA", "picture.invalid", "Envie uma foto em JPEG de até 400 KB.")]
    [InlineData("", "picture.invalid", "Envie uma foto em JPEG de até 400 KB.")]
    public async Task What_is_not_a_jpeg_is_refused(string base64, string code, string message)
    {
        var world = new ProfileWorld(CompanyReach.Collaborator);

        var result = await world.SavePicture.HandleAsync(new SaveProfilePictureCommand(base64), CancellationToken.None);

        Assert.Equal((code, message, ErrorKind.Validation), (result.Error.Code, result.Error.Message, result.Error.Kind));
        Assert.Empty(world.Steps);
    }

    [Fact]
    public async Task A_picture_is_kept_without_its_metadata_and_written_down_at_the_moment_it_changed()
    {
        var world = new ProfileWorld(CompanyReach.Collaborator);

        var result = await world.SavePicture.HandleAsync(new SaveProfilePictureCommand(Picture), CancellationToken.None);

        var kept = Assert.Single(world.Store.KeptPictures);
        Assert.Equal(ProfileWorld.Jpeg().Length - ProfileWorld.ExifLength, kept.Picture.Length);
        var version = Convert.ToHexString(SHA256.HashData(kept.Picture)).ToLowerInvariant()[..16];
        Assert.Equal(version, kept.Version);
        Assert.Equal(new SavedPicture(world.Me, version), result.Value);
        Assert.Equal(world.CurrentTenantId, kept.TenantId);
        var line = Assert.Single(world.Audit);
        Assert.Equal((ProfileAuditActions.PictureChanged, world.Me.ToString("D")), (line.Action, line.SubjectId));
        Assert.Equal(kept.At, line.OccurredAt);
        Assert.Equal(["keep", "audit", "commit"], world.Steps);
    }

    [Fact]
    public async Task An_account_that_is_gone_does_not_change_its_picture()
    {
        var world = new ProfileWorld(CompanyReach.Collaborator);
        world.Store.Accounts.Clear();

        var result = await world.SavePicture.HandleAsync(new SaveProfilePictureCommand(Picture), CancellationToken.None);

        Assert.Equal(("picture.change.signed_out", ErrorKind.Forbidden), (result.Error.Code, result.Error.Kind));
        Assert.Empty(world.Steps);
    }

    [Fact]
    public async Task Removing_a_picture_that_is_not_there_is_done()
    {
        var world = new ProfileWorld(CompanyReach.Collaborator);

        var result = await world.RemovePicture.HandleAsync(new RemoveProfilePictureCommand(null), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Empty(world.Steps);
    }

    [Fact]
    public async Task Without_a_session_no_picture_is_removed()
    {
        var world = new ProfileWorld(CompanyReach.Collaborator) { UserId = null };

        var result = await world.RemovePicture.HandleAsync(new RemoveProfilePictureCommand(null), CancellationToken.None);

        Assert.Equal(
            ("picture.remove.signed_out", "Entre de novo para remover a foto.", ErrorKind.Forbidden),
            (result.Error.Code, result.Error.Message, result.Error.Kind));
    }

    [Fact]
    public async Task A_person_removes_their_own_picture()
    {
        var world = new ProfileWorld(CompanyReach.Collaborator);
        world.Store.Pictures[world.Me] = new ProfileOwner(world.CurrentTenantId);

        var result = await world.RemovePicture.HandleAsync(new RemoveProfilePictureCommand(null), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal([world.Me], world.Store.Removed);
        var line = Assert.Single(world.Audit);
        Assert.Equal((ProfileAuditActions.PictureRemoved, world.Me.ToString("D")), (line.Action, line.SubjectId));
        Assert.Equal(["remove", "audit", "commit"], world.Steps);
        Assert.Empty(world.Store.ModerationAsked);
    }

    [Fact]
    public async Task A_collaborator_does_not_take_down_someone_else_s_picture()
    {
        var world = new ProfileWorld(CompanyReach.Collaborator);
        var other = world.WithPicture(world.CurrentTenantId);
        world.Store.Moderated.Add(other);

        var result = await world.RemovePicture.HandleAsync(new RemoveProfilePictureCommand(other), CancellationToken.None);

        Assert.Equal(
            ("picture.forbidden", "Só a administração da empresa remove a foto de outra pessoa."),
            (result.Error.Code, result.Error.Message));
        Assert.Empty(world.Steps);
        Assert.Empty(world.Store.ModerationAsked);
    }

    [Fact]
    public async Task A_picture_of_another_company_is_not_taken_down()
    {
        var world = new ProfileWorld(CompanyReach.Administrator);
        var other = world.WithPicture(TenantId.New());
        world.Store.Moderated.Add(other);

        var result = await world.RemovePicture.HandleAsync(new RemoveProfilePictureCommand(other), CancellationToken.None);

        Assert.Equal("picture.forbidden", result.Error.Code);
        Assert.Empty(world.Steps);
        Assert.Empty(world.Store.ModerationAsked);
    }

    [Fact]
    public async Task Without_a_company_nobody_else_s_picture_is_taken_down()
    {
        var world = new ProfileWorld(CompanyReach.Operation, inACompany: false);
        var other = world.WithPicture(null);
        world.Store.Moderated.Add(other);

        var result = await world.RemovePicture.HandleAsync(new RemoveProfilePictureCommand(other), CancellationToken.None);

        Assert.Equal("picture.forbidden", result.Error.Code);
        Assert.Empty(world.Steps);
    }

    [Fact]
    public async Task Who_is_not_moderated_by_whoever_asks_keeps_their_picture()
    {
        var world = new ProfileWorld(CompanyReach.Coordinator([Guid.NewGuid()]));
        var other = world.WithPicture(world.CurrentTenantId);

        var result = await world.RemovePicture.HandleAsync(new RemoveProfilePictureCommand(other), CancellationToken.None);

        Assert.Equal("picture.forbidden", result.Error.Code);
        Assert.Equal([other], world.Store.ModerationAsked);
        Assert.Empty(world.Steps);
    }

    [Fact]
    public async Task An_administrator_takes_down_the_picture_of_who_they_moderate()
    {
        var world = new ProfileWorld(CompanyReach.Administrator);
        var other = world.WithPicture(world.CurrentTenantId);
        world.Store.Moderated.Add(other);

        var result = await world.RemovePicture.HandleAsync(new RemoveProfilePictureCommand(other), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal([other], world.Store.Removed);
        var line = Assert.Single(world.Audit);
        Assert.Equal((ProfileAuditActions.PictureTakenDown, other.ToString("D")), (line.Action, line.SubjectId));
        Assert.Equal(["remove", "audit", "commit"], world.Steps);
    }

    [Fact]
    public async Task Without_a_company_only_the_operation_reads_pictures()
    {
        var world = new ProfileWorld(CompanyReach.Collaborator, inACompany: false) { Picture = [1] };

        var result = await world.ReadPicture.HandleAsync(new ReadProfilePictureQuery(Guid.NewGuid()), CancellationToken.None);

        Assert.Equal(("picture.none", ErrorKind.NotFound), (result.Error.Code, result.Error.Kind));
        Assert.Null(world.PictureAsked);
    }

    [Fact]
    public async Task The_operation_reads_the_picture_of_any_company_even_inside_one()
    {
        var world = new ProfileWorld(CompanyReach.Operation) { Operation = true, Picture = [1, 2, 3] };
        var person = Guid.NewGuid();

        var result = await world.ReadPicture.HandleAsync(new ReadProfilePictureQuery(person), CancellationToken.None);

        Assert.Equal(new byte[] { 1, 2, 3 }, result.Value);
        Assert.Equal((person, (TenantId?)null), world.PictureAsked);
    }

    [Fact]
    public async Task A_company_reads_only_its_own_pictures()
    {
        var world = new ProfileWorld(CompanyReach.Collaborator);
        var person = Guid.NewGuid();

        var result = await world.ReadPicture.HandleAsync(new ReadProfilePictureQuery(person), CancellationToken.None);

        Assert.Equal(("picture.none", ErrorKind.NotFound), (result.Error.Code, result.Error.Kind));
        Assert.Equal((person, world.CurrentTenantId), world.PictureAsked);
    }
}
