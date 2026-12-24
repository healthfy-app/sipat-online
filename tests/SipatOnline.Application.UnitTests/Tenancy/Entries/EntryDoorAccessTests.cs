using SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Entries;

/// <summary>A company let in later starts its thirty days that day; turning it off and on again never moves them.</summary>
public sealed class EntryDoorAccessTests
{
    private static readonly DateTimeOffset LetInOn = new(2027, 1, 15, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Entry_allowed_later_starts_the_thirty_days_then()
    {
        var scene = await BoletoScene.WaitingAsync();
        Assert.Null(scene.Companies.Saved!.AccessUntil);
        scene.Clock.Now = LetInOn;

        await scene.MoveAsync("Allowed");

        Assert.Equal(new DateOnly(2027, 2, 14), scene.Companies.Saved!.AccessUntil);
        var record = scene.Audit.Records.Single(record => record.Action == "tenant.access_until");
        Assert.Equal(("operator-1", "sem prazo→2027-02-14 · compra"), (record.ActorId, record.Detail));
    }

    [Fact]
    public async Task Kept_out_before_it_ever_came_in_a_company_starts_its_thirty_days_the_day_it_is_let_in()
    {
        var scene = await BoletoScene.WaitingAsync();
        await scene.MoveAsync("Blocked");
        scene.Clock.Now = LetInOn;

        await scene.MoveAsync("Allowed");

        Assert.Equal((new DateOnly(2027, 2, 14), (DateTimeOffset?)LetInOn), (scene.Companies.Saved!.AccessUntil, scene.Order.LetInAt));
    }

    [Fact]
    public async Task Let_in_before_the_password_and_then_made_to_wait_a_company_did_not_come_in_yet()
    {
        var scene = await BoletoScene.IssuedAsync();
        await scene.MoveAsync("Allowed");
        await scene.MoveAsync("Waiting");
        await scene.ActivateAsync();
        Assert.Null(scene.Companies.Saved!.AccessUntil);
        scene.Clock.Now = LetInOn;

        await scene.MoveAsync("Allowed");

        Assert.Equal(new DateOnly(2027, 2, 14), scene.Companies.Saved!.AccessUntil);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Letting_back_in_a_company_without_date_gives_it_none(bool bornOpen)
    {
        var scene = bornOpen ? await BoletoScene.IssuedAsync() : await BoletoScene.WaitingAsync();
        await scene.MoveAsync("Allowed");
        if (bornOpen) await scene.ActivateAsync();
        // an existing company of the site, with no term
        await scene.Companies.SaveAsync(scene.Companies.Saved! with { AccessUntil = null }, CancellationToken.None);
        await scene.MoveAsync("Blocked");
        scene.Audit.Records.Clear();

        await scene.MoveAsync("Allowed");

        Assert.True(scene.Companies.Saved!.IsActive);
        Assert.Null(scene.Companies.Saved.AccessUntil);
        Assert.DoesNotContain(scene.Audit.Records, record => record.Action == "tenant.access_until");
    }

    [Fact]
    public async Task Turning_off_keeps_the_date()
    {
        var scene = await BoletoScene.WaitingAsync();
        scene.Clock.Now = LetInOn;
        await scene.MoveAsync("Allowed");

        await scene.MoveAsync("Blocked");

        Assert.False(scene.Companies.Saved!.IsActive);
        Assert.Equal(new DateOnly(2027, 2, 14), scene.Companies.Saved.AccessUntil);
    }

    [Fact]
    public async Task Turning_on_again_keeps_an_existing_date()
    {
        var scene = await BoletoScene.WaitingAsync();
        scene.Clock.Now = LetInOn;
        await scene.MoveAsync("Allowed");
        await scene.MoveAsync("Blocked");
        scene.Clock.Now = LetInOn.AddDays(10);

        await scene.MoveAsync("Allowed");

        Assert.True(scene.Companies.Saved!.IsActive);
        Assert.Equal(new DateOnly(2027, 2, 14), scene.Companies.Saved.AccessUntil);
        Assert.Single(scene.Audit.Records, record => record.Action == "tenant.access_until");
    }
}
