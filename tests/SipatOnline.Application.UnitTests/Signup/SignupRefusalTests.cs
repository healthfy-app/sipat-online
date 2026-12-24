using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Signup;
using SipatOnline.Identity.Domain.Signup;
using static SipatOnline.Application.UnitTests.Signup.SignupWorld;

namespace SipatOnline.Application.UnitTests.Signup;

/// <summary>What keeps a form from becoming a request: the link, the address, who already exists, the list and the password.</summary>
public sealed class SignupRefusalTests
{
    [Fact]
    public async Task Outside_a_company_s_address_nobody_signs_up()
    {
        var world = new SignupWorld { InACompany = false };

        var result = await world.RegisterAsync(Form());

        Assert.Equal((SignupErrors.UnknownLink, ErrorKind.NotFound), (result.Error, result.Error.Kind));
        Assert.Empty(world.Steps);
    }

    [Fact]
    public async Task A_receipt_that_is_not_one_is_refused()
    {
        var result = await new SignupWorld().RegisterAsync(Form(receipt: "curto"));

        Assert.Equal(("signup.receipt.invalid", ErrorKind.Validation), (result.Error.Code, result.Error.Kind));
    }

    [Fact]
    public async Task The_key_of_another_company_opens_nothing_here()
    {
        var world = new SignupWorld();
        world.Link = world.Link with { TenantId = TenantId.New() };

        var result = await world.RegisterAsync(Form());

        Assert.Equal(SignupErrors.UnknownLink, result.Error);
    }

    [Theory]
    [InlineData("closed", "signup.link.closed", ErrorKind.Gone)]
    [InlineData("expired", "signup.link.expired", ErrorKind.Gone)]
    [InlineData("full", "signup.link.full", ErrorKind.Conflict)]
    public async Task A_link_that_takes_nobody_says_why(string how, string code, ErrorKind kind)
    {
        var world = new SignupWorld();
        world.Link = how switch
        {
            "closed" => world.Link with { IsOpen = false },
            "expired" => world.Link with { ExpiresAt = Now },
            _ => world.Link with { UsedCount = world.Link.MaxPeople }
        };

        var result = await world.RegisterAsync(Form());

        Assert.Equal((code, kind), (result.Error.Code, result.Error.Kind));
        Assert.Empty(world.Steps);
    }

    [Fact]
    public async Task A_link_that_filled_up_meanwhile_says_so_and_saves_nothing()
    {
        var world = new SignupWorld { Meanwhile = link => link with { UsedCount = link.MaxPeople } };

        var result = await world.RegisterAsync(Form());

        Assert.Equal(SignupErrors.LinkFull, result.Error);
        Assert.Equal(["hash", "begin", "take", "dispose"], world.Steps);
    }

    [Fact]
    public async Task A_closed_login_page_takes_nobody()
    {
        var world = new SignupWorld();
        world.Door = world.Door with { IsOpen = false };

        var result = await world.RegisterAsync(Form(door: true));

        Assert.Equal((SignupErrors.DoorClosed, ErrorKind.Gone), (result.Error, result.Error.Kind));
    }

    [Fact]
    public async Task The_line_of_the_login_page_has_an_end()
    {
        var world = new SignupWorld { MaxPeople = 50, DoorWaiting = 200 };

        var result = await world.RegisterAsync(Form(door: true));

        Assert.Equal((SignupErrors.DoorFull, ErrorKind.Conflict), (result.Error, result.Error.Kind));
        Assert.Equal(["hash", "keep-door", "begin", "take", "door-line", "dispose"], world.Steps);
    }

    [Fact]
    public async Task Past_30_refusals_in_a_minute_an_address_gets_no_answer()
    {
        var world = new SignupWorld();
        world.Attempts[SignupRefusalCounter.Refusals(world.Tenant, Address, Now)] = world.Limits.RefusalsPerMinute;

        var result = await world.RegisterAsync(Form());

        Assert.Equal((SignupErrors.TooMany, ErrorKind.TooManyRequests), (result.Error, result.Error.Kind));
        Assert.Empty(world.Steps);
    }

    [Fact]
    public async Task The_addresses_of_one_connection_by_IPv6_are_counted_as_one()
    {
        var world = new SignupWorld();
        world.Attempts[SignupRefusalCounter.Refusals(world.Tenant, "2001:db8:1:2::7", Now)] = world.Limits.RefusalsPerMinute;

        var result = await world.RegisterAsync(Form() with { Address = "2001:db8:1:2:a:b:c:d" });

        Assert.Equal(SignupErrors.TooMany, result.Error);
    }

    [Fact]
    public async Task The_login_page_takes_so_many_forms_from_one_address_in_a_minute()
    {
        var world = new SignupWorld();
        var forms = SignupDoor.Forms(world.Tenant, Address, Now);
        world.Attempts[forms] = world.Limits.DoorFormsPerMinute;

        var result = await world.RegisterAsync(Form(door: true));

        Assert.Equal((SignupErrors.Busy, ErrorKind.TooManyRequests), (result.Error, result.Error.Kind));
        Assert.Equal(world.Limits.DoorFormsPerMinute + 1, world.Attempts[forms]);
    }

    [Fact]
    public async Task Who_already_has_an_account_is_told_so_and_the_refusal_is_counted()
    {
        var world = new SignupWorld();
        world.People.Add((Normalized("4521"), "4521", "João Lima"));

        var result = await world.RegisterAsync(Form());

        Assert.Equal((SignupErrors.PersonExists, ErrorKind.Conflict), (result.Error, result.Error.Kind));
        Assert.Equal(1, world.Attempts[SignupRefusalCounter.Refusals(world.Tenant, Address, Now)]);
        Assert.Empty(world.Steps);
    }

    [Fact]
    public async Task The_thirtieth_refusal_of_the_minute_is_still_told_and_then_the_address_waits()
    {
        var world = new SignupWorld();
        world.People.Add((Normalized("4521"), "4521", "João Lima"));
        world.Attempts[SignupRefusalCounter.Refusals(world.Tenant, Address, Now)] = world.Limits.RefusalsPerMinute - 1;

        var thirtieth = await world.RegisterAsync(Form());
        var next = await world.RegisterAsync(Form());

        Assert.Equal(SignupErrors.PersonExists, thirtieth.Error);
        Assert.Equal(SignupErrors.TooMany, next.Error);
    }

    [Fact]
    public async Task At_the_login_page_only_who_says_the_owner_s_name_learns_the_login_exists()
    {
        var world = new SignupWorld();
        world.People.Add((Normalized("4521"), "4521", "João Lima"));

        var stranger = await world.RegisterAsync(Form(door: true));
        var owner = await world.RegisterAsync(Form(name: "João Lima", door: true, receipt: Receipt + "x"));

        Assert.Equal(SignupReceipt.Pending, stranger.Value.Status);
        Assert.Equal(SignupErrors.PersonExists, owner.Error);
    }

    [Fact]
    public async Task Who_is_waiting_with_the_registration_is_not_asked_twice()
    {
        var world = new SignupWorld();
        world.Waiting.Add((Normalized("4521"), "4521", "hash:outra"));

        var result = await world.RegisterAsync(Form());

        Assert.Equal((SignupErrors.Waiting, ErrorKind.Conflict), (result.Error, result.Error.Kind));
    }

    [Fact]
    public async Task Who_is_on_the_list_is_not_held_by_someone_waiting_with_their_number()
    {
        var world = new SignupWorld();
        world.Waiting.Add((Normalized("4521"), "4521", "hash:outra"));
        world.PutOnTheList("Maria Souza");

        var result = await world.RegisterAsync(Form());

        Assert.Equal(SignupReceipt.Pending, result.Value.Status);
    }

    [Fact]
    public async Task A_link_only_for_the_list_refuses_who_is_not_on_it_and_counts_the_miss()
    {
        var world = new SignupWorld();
        world.Link = world.Link with { Gate = SignupGate.RosterOnly };
        world.PutOnTheList("João Lima");

        var result = await world.RegisterAsync(Form());

        Assert.Equal((SignupErrors.NotOnRoster, ErrorKind.Forbidden), (result.Error, result.Error.Kind));
        Assert.Equal(1, world.CountedMisses);
        Assert.Equal(1, world.Attempts[SignupRefusalCounter.Refusals(world.Tenant, Address, Now)]);
        Assert.Empty(world.Steps);
    }

    [Fact]
    public async Task A_name_and_registration_not_together_on_the_list_is_a_miss_of_the_link()
    {
        var world = new SignupWorld();
        world.PutOnTheList("João Lima");

        await world.RegisterAsync(Form());

        Assert.Contains("take:missed", world.Steps);
    }

    [Theory]
    [InlineData("Senha", "A senha precisa de pelo menos 6 caracteres.")]
    [InlineData("452100", "A senha não pode ser igual ao login.")]
    public async Task A_password_that_cannot_be_used_is_refused(string password, string message)
    {
        var result = await new SignupWorld().RegisterAsync(Form(registration: "452100", password: password));

        Assert.Equal(("signup.password.invalid", message, ErrorKind.Validation), (result.Error.Code, result.Error.Message, result.Error.Kind));
    }

    [Fact]
    public async Task A_registration_that_cannot_be_a_login_is_refused()
    {
        var result = await new SignupWorld().RegisterAsync(Form(registration: new string('7', 200)));

        Assert.Equal("signup.registration.invalid", result.Error.Code);
    }
}
