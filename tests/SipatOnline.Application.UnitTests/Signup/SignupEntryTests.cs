using SipatOnline.Identity.Application.Signup;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Domain.Users;
using static SipatOnline.Application.UnitTests.Signup.SignupWorld;

namespace SipatOnline.Application.UnitTests.Signup;

/// <summary>Who is let in at once and who waits for the company, and what is saved, in one transaction, for each.</summary>
public sealed class SignupEntryTests
{
    [Fact]
    public async Task Who_is_on_the_list_by_an_instant_link_is_in_at_once_with_the_list_s_name_and_place()
    {
        var world = new SignupWorld();
        world.Link = world.Link with { Instant = true };
        var (line, unit, sector) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        world.Roster["4521"] = new SignupRosterLine(line, "Maria Aparecida Souza", unit, sector, null);

        var result = await world.RegisterAsync(Form(name: "maria souza"));

        Assert.Equal(new SignupReceipt(SignupReceipt.Approved, "4521", "Maria Aparecida Souza"), result.Value);
        Assert.Equal(["hash", "begin", "take", "misses", "seat", "claim", "audit", "save:Saved", "commit", "dispose", "arrived"], world.Steps);
        var account = Assert.Single(world.Created);
        Assert.Equal(("Maria Aparecida Souza", unit, sector, "hash:" + Password),
            (account.Person.Account.DisplayName.Value, account.Person.UnitId, account.Person.SectorId, account.PasswordHash));
        var request = Assert.Single(world.Saved);
        Assert.Equal((SignupStatus.Approved, (DateTimeOffset?)Now, (SignupWaitingData?)null), (request.Status, request.DecidedAt, request.Waiting));
        Assert.Equal([(line, request.UserId!.Value)], world.Claimed);
        Assert.Equal([request.UserId!.Value], world.Arrived);
        var audit = Assert.Single(world.Audit);
        Assert.Equal(("signup", SignupAuditActions.EnteredByList, "signup_request", request.Id.ToString("D")), (audit.ActorId, audit.Action, audit.SubjectType, audit.SubjectId));
    }

    [Fact]
    public async Task Who_is_not_on_the_list_waits_for_the_company()
    {
        var world = new SignupWorld();

        var result = await world.RegisterAsync(Form());

        Assert.Equal(new SignupReceipt(SignupReceipt.Pending, "4521", "Maria Souza"), result.Value);
        Assert.Equal(["hash", "begin", "take", "audit", "save:Saved", "commit", "dispose"], world.Steps);
        var request = Assert.Single(world.Saved);
        Assert.Equal((SignupStatus.Pending, (DateTimeOffset?)null, (Guid?)null, ReceiptHash), (request.Status, request.DecidedAt, request.UserId, request.ReceiptHash));
        Assert.Equal(new SignupWaitingData("Maria Souza", ProfileText.CatalogKey("Maria Souza"), "4521", null, null, null, null, "4521", Normalized("4521"), false,
            "hash:" + Password, null, null), request.Waiting);
        Assert.Empty(world.Created);
        Assert.Empty(world.Arrived);
        Assert.Equal(SignupAuditActions.Received, Assert.Single(world.Audit).Action);
    }

    [Fact]
    public async Task Without_a_registration_the_login_is_made_from_the_name_past_the_ones_taken()
    {
        var world = new SignupWorld();
        world.Link = world.Link with { Registration = SignupField.None };
        world.Taken.Add(Normalized("maria.souza"));

        var result = await world.RegisterAsync(Form(registration: "9999"));

        Assert.Equal("maria.souza2", result.Value.Login);
        Assert.Equal(["hash", "begin", "take", "logins", "audit", "save:Saved", "commit", "dispose"], world.Steps);
        var waiting = Assert.Single(world.Saved).Waiting!;
        Assert.Equal((true, (string?)null, Normalized("maria.souza2")), (waiting.LoginGenerated, waiting.RegistrationNumber, waiting.NormalizedLogin));
    }

    [Fact]
    public async Task A_direct_link_lets_in_whoever_signs_up()
    {
        var world = new SignupWorld();
        world.Link = world.Link with { Gate = SignupGate.Direct };

        var result = await world.RegisterAsync(Form());

        Assert.Equal(SignupReceipt.Approved, result.Value.Status);
        Assert.Equal("Maria Souza", Assert.Single(world.Created).Person.Account.DisplayName.Value);
        Assert.Empty(world.Claimed);
        Assert.Equal(SignupAuditActions.EnteredByLink, Assert.Single(world.Audit).Action);
    }

    [Fact]
    public async Task Without_a_seat_in_what_the_company_bought_even_a_direct_link_waits()
    {
        var world = new SignupWorld { HasSeat = false };
        world.Link = world.Link with { Gate = SignupGate.Direct };

        var result = await world.RegisterAsync(Form());

        Assert.Equal(SignupReceipt.Pending, result.Value.Status);
        Assert.Empty(world.Created);
        Assert.NotNull(Assert.Single(world.Saved).Waiting);
    }

    [Fact]
    public async Task A_link_people_have_been_guessing_with_stops_letting_the_list_in_by_itself()
    {
        var world = new SignupWorld { LinkMisses = SignupGuard.MissLimit(100) };
        world.Link = world.Link with { Instant = true };
        world.Roster["4521"] = new SignupRosterLine(Guid.NewGuid(), "Maria Souza", null, null, null);

        var result = await world.RegisterAsync(Form());

        Assert.Equal(SignupReceipt.Pending, result.Value.Status);
        Assert.DoesNotContain("seat", world.Steps);
        Assert.Empty(world.Created);
    }

    [Fact]
    public async Task When_someone_else_claims_the_list_line_first_the_person_waits_with_what_they_typed()
    {
        var world = new SignupWorld { ClaimWorks = false };
        world.Link = world.Link with { Instant = true };
        world.Roster["4521"] = new SignupRosterLine(Guid.NewGuid(), "Maria Aparecida Souza", Guid.NewGuid(), null, null);

        var result = await world.RegisterAsync(Form(name: "Maria Souza"));

        Assert.Equal(SignupReceipt.Pending, result.Value.Status);
        Assert.Empty(world.Created);
        Assert.Empty(world.Arrived);
        var waiting = Assert.Single(world.Saved).Waiting!;
        Assert.Equal(("Maria Souza", false), (waiting.Name, waiting.LoginGenerated));
    }

    [Fact]
    public async Task The_login_page_always_waits_even_for_who_is_on_the_list()
    {
        var world = new SignupWorld();
        world.Door = world.Door with { Instant = true };
        world.Roster["4521"] = new SignupRosterLine(Guid.NewGuid(), "Maria Souza", null, null, null);

        var result = await world.RegisterAsync(Form(door: true));

        Assert.Equal(SignupReceipt.Pending, result.Value.Status);
        Assert.Equal(["hash", "keep-door", "begin", "take", "door-line", "audit", "save:Saved", "commit", "dispose"], world.Steps);
        Assert.Equal(world.Door.Id, Assert.Single(world.Saved).LinkId);
        Assert.NotEqual(Guid.Empty, world.Door.Id);
    }

    [Fact]
    public async Task Two_sends_at_once_from_one_device_answer_with_the_one_that_got_in()
    {
        var world = new SignupWorld { Twin = new SignupRequestFacts(SignupStatus.Pending, null, "4521", "Maria Souza", null, null) };
        world.Outcomes.Enqueue(SignupSaveOutcome.ReceiptTaken);

        var result = await world.RegisterAsync(Form());

        Assert.Equal(new SignupReceipt(SignupReceipt.Pending, "4521", "Maria Souza"), result.Value);
        Assert.DoesNotContain("commit", world.Steps);
        Assert.Empty(world.Saved);
    }

    [Fact]
    public async Task A_login_made_from_the_name_and_taken_meanwhile_is_drawn_again()
    {
        var world = new SignupWorld();
        world.Link = world.Link with { Registration = SignupField.None };
        world.Outcomes.Enqueue(SignupSaveOutcome.LoginTaken);

        var result = await world.RegisterAsync(Form(registration: null));

        Assert.Equal(SignupReceipt.Pending, result.Value.Status);
        Assert.Equal(2, world.Steps.Count(step => step == "begin"));
        Assert.Equal(2, world.Steps.Count(step => step == "logins"));
        Assert.Single(world.Saved);
    }

    [Fact]
    public async Task After_nine_logins_taken_meanwhile_the_answer_is_to_try_again_in_a_while()
    {
        var world = new SignupWorld();
        world.Link = world.Link with { Registration = SignupField.None };
        for (var time = 0; time < 9; time++) world.Outcomes.Enqueue(SignupSaveOutcome.LoginTaken);
        world.Outcomes.Enqueue(SignupSaveOutcome.Saved);

        var result = await world.RegisterAsync(Form(registration: null));

        Assert.Equal(SignupErrors.Busy, result.Error);
        Assert.Equal(9, world.Steps.Count(step => step == "begin"));
        Assert.Empty(world.Saved);
    }

    [Fact]
    public async Task A_registration_taken_meanwhile_is_refused_as_waiting()
    {
        var world = new SignupWorld();
        world.Outcomes.Enqueue(SignupSaveOutcome.LoginTaken);

        var result = await world.RegisterAsync(Form());

        Assert.Equal(SignupErrors.Waiting, result.Error);
        Assert.Equal(1, world.Steps.Count(step => step == "begin"));
    }

    [Fact]
    public async Task The_same_device_sending_again_gets_its_first_answer_and_nothing_else_happens()
    {
        var world = new SignupWorld();
        world.Requests[ReceiptHash] = new SignupRequestFacts(SignupStatus.Pending, null, "4521", "Maria Souza", null, null);
        world.Link = world.Link with { IsOpen = false };

        var result = await world.RegisterAsync(Form());

        Assert.Equal(new SignupReceipt(SignupReceipt.Pending, "4521", "Maria Souza"), result.Value);
        Assert.Empty(world.Steps);
    }
}
