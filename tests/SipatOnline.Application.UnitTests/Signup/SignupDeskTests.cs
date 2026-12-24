using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Signup;
using SipatOnline.Identity.Application.Signup.Desk;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Application.UnitTests.Signup;

public sealed class SignupDeskTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    [Fact]
    public void Alerts_say_what_does_not_match_the_company()
    {
        var unit = Guid.NewGuid();
        var people = new[] { new SignupKnownPerson("Ana Lima", "ANA", "100", unit), new SignupKnownPerson("Bia Reis", "BIA", null, Guid.NewGuid()), new SignupKnownPerson("Davi Antigo", "300", "300", Guid.NewGuid()) };
        var lines = new Dictionary<string, SignupRosterMatch>
        {
            ["200"] = new("Carla Souza", null),
            ["300"] = new("Davi Melo", Guid.NewGuid()),
            ["100"] = new("Ana Lima", null),
        };
        var asking = new[]
        {
            new SignupAsking(Guid.NewGuid(), "Ana Lima", ProfileText.CatalogKey("Ana Lima"), "100", "100"),
            new SignupAsking(Guid.NewGuid(), "Carla Souza", ProfileText.CatalogKey("Carla Souza"), "200", "200"),
            new SignupAsking(Guid.NewGuid(), "Karla Sousa", ProfileText.CatalogKey("Karla Sousa"), "200", "200"),
            new SignupAsking(Guid.NewGuid(), "Davi Melo", ProfileText.CatalogKey("Davi Melo"), "300", "300"),
            new SignupAsking(Guid.NewGuid(), "Edu Paz", ProfileText.CatalogKey("Edu Paz"), "400", "400"),
            new SignupAsking(Guid.NewGuid(), "Bia Reis", ProfileText.CatalogKey("Bia Reis"), null, null),
            new SignupAsking(Guid.NewGuid(), "Fábio", ProfileText.CatalogKey("Fábio"), null, "BIA"),
        };
        var whole = SignupAlerts.For(CompanyReach.Administrator, true, asking, people, lines);
        var coordinator = SignupAlerts.For(CompanyReach.Coordinator([unit]), true, asking, people, lines);

        Assert.Equal(["taken", "same_name"], whole[asking[0].Id].Alerts);
        Assert.Empty(whole[asking[1].Id].Alerts);
        Assert.Equal(["other_name"], whole[asking[2].Id].Alerts);
        Assert.Equal("Carla Souza", whole[asking[2].Id].ListName);
        Assert.Equal(["claimed"], whole[asking[3].Id].Alerts);
        Assert.Equal(["off_list"], whole[asking[4].Id].Alerts);
        Assert.Equal(["off_list", "same_name"], whole[asking[5].Id].Alerts);
        Assert.Equal(["taken", "off_list"], whole[asking[6].Id].Alerts);
        // to a coordinator, nobody outside their units: not the name taken there, nor the HR list's name
        Assert.Equal(["off_list"], coordinator[asking[5].Id].Alerts);
        Assert.Null(coordinator[asking[2].Id].ListName);
    }

    [Fact]
    public void Without_a_list_nobody_is_off_it()
    {
        var asking = new[] { new SignupAsking(Guid.NewGuid(), "Edu Paz", ProfileText.CatalogKey("Edu Paz"), "400", "400") };

        Assert.Empty(SignupAlerts.For(CompanyReach.Administrator, false, asking, [], new Dictionary<string, SignupRosterMatch>())[asking[0].Id].Alerts);
    }

    [Fact]
    public async Task Approving_lets_people_in_with_their_picture_and_tells_the_trainings()
    {
        var world = new DeskWorld(CompanyReach.Administrator);
        var ana = world.Add("Ana Lima", "100", picture: [1, 2, 3], pictureVersion: "v1");
        var bia = world.Add("Bia Reis", "200", picture: [4]);

        var result = await world.Approve.HandleAsync(new ApproveSignupsCommand([ana.Id, bia.Id, ana.Id], false), None);

        Assert.Equal(2, result.Value.Done);
        Assert.Empty(result.Value.Left);
        Assert.True(world.Committed);
        Assert.Equal(["100", "200"], world.Accounts.Select(account => account.Person.Account.LoginIdentifier.Value));
        Assert.Equal(["hash:Ana Lima", "hash:Bia Reis"], world.Accounts.Select(account => account.PasswordHash));
        Assert.Equal([[1, 2, 3], [4]], world.Accounts.Select(account => account.Picture!));
        Assert.All(world.Decided.Values, decided => Assert.Equal((SignupStatus.Approved, world.Me), (decided.Status, decided.DecidedBy!.Value)));
        Assert.Equal(world.Decided.Values.Select(decided => decided.UserId!.Value).Order(), Assert.Single(world.Arrival.Told).Select(userId => userId.Value).Order());
        Assert.Equal(["signup.request.approved", "signup.request.approved"], world.Audit.Select(record => record.Action));
        Assert.Equal((true, "signup_request"), (world.SeatsToldTheNumbers!.Value, world.Audit[0].SubjectType));
    }

    [Fact]
    public async Task The_pictures_can_stay_behind()
    {
        var world = new DeskWorld(CompanyReach.Administrator);
        var ana = world.Add("Ana Lima", "100", picture: [1], pictureVersion: "v1");

        await world.Approve.HandleAsync(new ApproveSignupsCommand([ana.Id], true), None);

        Assert.Null(Assert.Single(world.Accounts).Picture);
    }

    [Fact]
    public async Task Whose_registration_went_to_someone_else_stays_waiting_and_a_login_made_from_the_name_gives_way()
    {
        var world = new DeskWorld(CompanyReach.Administrator);
        world.People.Add(new SignupKnownPerson("Outro", "100", "100", null));
        world.People.Add(new SignupKnownPerson("Outra", "BIA.REIS", null, null));
        world.Logins.Taken.Add("BIA.REIS");
        var ana = world.Add("Ana Lima", "100");
        var bia = world.Add("Bia Reis", login: "bia.reis", generated: true);
        var caio = world.Add("Caio Dias", login: "bia.reis");

        var result = await world.Approve.HandleAsync(new ApproveSignupsCommand([ana.Id, bia.Id, caio.Id], false), None);

        Assert.Equal(1, result.Value.Done);
        Assert.Equal([(ana.Id, SignupDeskErrors.RegistrationLeftOut.Message), (caio.Id, SignupDeskErrors.RegistrationLeftOut.Message)],
            result.Value.Left.Select(left => (left.Id, left.Reason)));
        Assert.Equal("BIA.REIS2", Assert.Single(world.Accounts).Person.Account.LoginIdentifier.NormalizedValue);
        Assert.False(world.Decided.ContainsKey(ana.Id));
    }

    [Fact]
    public async Task Without_room_in_what_the_company_bought_nobody_is_let_in()
    {
        var world = new DeskWorld(CompanyReach.Coordinator([Guid.NewGuid()]));
        world.SeatsFull = new DomainError("tenant.people_limit.reached", "Sem vagas.", ErrorKind.Conflict);
        var unit = ((CompanyReach)world.Reach).Narrow(PeopleScope.Everyone).Units!.Single();
        var ana = world.Add("Ana Lima", "100", unit);

        var result = await world.Approve.HandleAsync(new ApproveSignupsCommand([ana.Id], false), None);

        Assert.Equal(world.SeatsFull, result.Error);
        Assert.False(world.SeatsToldTheNumbers!.Value);
        Assert.Equal((false, 0, 0), (world.Committed, world.Accounts.Count, world.Audit.Count));
    }

    [Fact]
    public async Task A_login_saved_by_someone_else_at_the_same_moment_undoes_the_whole_decision()
    {
        var world = new DeskWorld(CompanyReach.Administrator) { SaveConflicts = true };
        var ana = world.Add("Ana Lima", "100");

        var result = await world.Approve.HandleAsync(new ApproveSignupsCommand([ana.Id], false), None);

        Assert.Equal((SignupDeskErrors.Conflict, ErrorKind.Conflict), (result.Error, result.Error.Kind));
        Assert.Equal((false, 0, 0, 0), (world.Committed, world.Accounts.Count, world.Arrival.Told.Count, world.Audit.Count));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public async Task From_one_to_a_hundred_people_at_a_time(int count)
    {
        var world = new DeskWorld(CompanyReach.Administrator);
        var ids = Enumerable.Range(0, count).Select(_ => Guid.NewGuid()).ToArray();

        Assert.Equal(SignupDeskErrors.TooManyIds, (await world.Approve.HandleAsync(new ApproveSignupsCommand(ids, false), None)).Error);
        Assert.Equal(SignupDeskErrors.TooManyIds, (await world.Refuse.HandleAsync(new RefuseSignupsCommand(ids), None)).Error);
        Assert.Equal(SignupDeskErrors.TooManyIds, (await world.Unplace.HandleAsync(new UnplaceSignupsCommand(ids), None)).Error);
    }

    [Fact]
    public async Task A_coordinator_decides_only_about_who_is_of_their_units()
    {
        var unit = Guid.NewGuid();
        var world = new DeskWorld(CompanyReach.Coordinator([unit]));
        var theirs = world.Add("Ana Lima", "100", unit);
        var other = world.Add("Bia Reis", "200", Guid.NewGuid());
        var none = world.Add("Caio Dias", "300");

        var result = await world.Refuse.HandleAsync(new RefuseSignupsCommand([theirs.Id, other.Id, none.Id]), None);

        Assert.Equal(1, result.Value.Done);
        Assert.Equal([theirs.Id], world.Decided.Keys);
    }

    [Fact]
    public async Task Refusing_gives_each_link_its_places_back()
    {
        var world = new DeskWorld(CompanyReach.Administrator);
        var (first, second) = (Guid.NewGuid(), Guid.NewGuid());
        var people = new[] { world.Add("Ana", link: second), world.Add("Bia", link: first), world.Add("Caio", link: second), world.Add("Davi") };

        var result = await world.Refuse.HandleAsync(new RefuseSignupsCommand(people.Select(person => person.Id).ToArray()), None);

        Assert.Equal(4, result.Value.Done);
        Assert.Equal(new[] { (first, 1), (second, 2) }.OrderBy(item => item.Item1), world.PlacesBack);
        Assert.All(world.Decided.Values, decided => Assert.Equal((SignupStatus.Refused, (Guid?)null), (decided.Status, decided.UserId)));
        Assert.Equal(4, world.Audit.Count(record => record.Action == "signup.request.refused"));
        Assert.True(world.Committed);
    }

    [Fact]
    public async Task Not_of_my_unit_hands_back_only_who_had_a_unit()
    {
        var world = new DeskWorld(CompanyReach.Administrator);
        var placed = world.Add("Ana", unit: Guid.NewGuid());
        var unplaced = world.Add("Bia");

        var result = await world.Unplace.HandleAsync(new UnplaceSignupsCommand([placed.Id, unplaced.Id]), None);

        Assert.Equal(1, result.Value.Done);
        Assert.Null(world.Find(placed.Id).UnitId);
        Assert.Equal(("signup.request.not_of_unit", placed.Id.ToString("D")), (Assert.Single(world.Audit).Action, world.Audit[0].SubjectId));
    }

    [Fact]
    public async Task The_list_shows_a_page_with_places_pictures_and_the_ones_on_the_HR_list()
    {
        var world = new DeskWorld(CompanyReach.Administrator);
        var (unit, door) = (Guid.NewGuid(), Guid.NewGuid());
        world.ActiveUnits.Add(unit);
        world.DoorId = door;
        world.Roster["100"] = new SignupRosterMatch("Ana Lima", null);
        var ana = world.Add("Ana Lima", "100", unit, door, pictureVersion: "v9");
        world.Add("Bia Reis", "200");

        var queue = (await world.List.HandleAsync(new ListSignupRequestsQuery(PeopleScope.Everyone, null, null, 0), None)).Value;
        var clean = (await world.Clean.HandleAsync(new ListCleanSignupsQuery(PeopleScope.Everyone, null), None)).Value;
        var searched = (await world.List.HandleAsync(new ListSignupRequestsQuery(PeopleScope.Everyone, null, "  BIA ", 1), None)).Value;

        Assert.Equal((2, 1, true), (queue.Total, queue.Clean, queue.Listed));
        var first = queue.Items[0];
        Assert.Equal(("Obra Norte", $"/api/signup/pictures/{ana.Id:D}?v=v9", true), (first.Unit, first.Picture, first.AtLogin));
        Assert.Equal(["off_list"], queue.Items[1].Alerts);
        Assert.Equal([ana.Id], clean);
        Assert.Equal((1, 0), (searched.Total, searched.Items.Count));
    }

    [Fact]
    public async Task Without_a_list_approve_all_takes_nobody()
    {
        var world = new DeskWorld(CompanyReach.Administrator);
        world.Add("Ana Lima", "100");

        Assert.Empty((await world.Clean.HandleAsync(new ListCleanSignupsQuery(PeopleScope.Everyone, null), None)).Value);
        Assert.Equal(0, (await world.List.HandleAsync(new ListSignupRequestsQuery(PeopleScope.Everyone, null, null, 0), None)).Value.Clean);
    }

    [Fact]
    public async Task The_pulse_counts_who_waits_and_when_the_last_came()
    {
        var world = new DeskWorld(CompanyReach.Administrator);
        world.Add("Ana");
        var last = world.Add("Bia");

        Assert.Equal(new SignupPulse(2, last.CreatedAt), (await world.Pulse.HandleAsync(new GetSignupPulseQuery(), None)).Value);
    }

    [Fact]
    public async Task A_picture_is_for_who_decides_and_the_operation_reads_it_in_any_company()
    {
        var operation = new DeskWorld(CompanyReach.Operation) { CurrentTenantId = null };
        var ana = operation.Add("Ana", picture: [7]);
        var collaborator = new DeskWorld(CompanyReach.Collaborator);
        var bia = collaborator.Add("Bia", picture: [8]);

        Assert.Equal([7], (await operation.Picture.HandleAsync(new GetSignupPictureQuery(ana.Id), None)).Value);
        Assert.Null(operation.PictureAskedOf);
        Assert.False((await collaborator.Picture.HandleAsync(new GetSignupPictureQuery(bia.Id), None)).IsSuccess);
    }
}
