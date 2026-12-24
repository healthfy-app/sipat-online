using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Signup.Desk;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Domain.Signup.Desk;

namespace SipatOnline.Application.UnitTests.Signup;

public sealed class SignupDeskTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    [Fact]
    public async Task Alerts_say_what_does_not_match_the_company()
    {
        var unit = Guid.NewGuid();
        var (whole, coordinator) = (Asked(CompanyReach.Administrator), Asked(CompanyReach.Coordinator([unit])));

        var seen = await AlertsAsync(whole);
        Assert.Equal(["taken", "same_name"], seen["Ana Lima"].Alerts);
        Assert.Empty(seen["Carla Souza"].Alerts);
        Assert.Equal(["other_name"], seen["Karla Sousa"].Alerts);
        Assert.Equal("Carla Souza", seen["Karla Sousa"].ListName);
        Assert.Equal(["claimed"], seen["Davi Melo"].Alerts);
        Assert.Equal(["off_list"], seen["Edu Paz"].Alerts);
        Assert.Equal(["off_list", "same_name"], seen["Bia Reis"].Alerts);
        Assert.Equal(["taken", "off_list"], seen["Fábio"].Alerts);
        // only who has nothing to say about them is taken by "approve all"
        var clean = (await whole.Clean.HandleAsync(new ListCleanSignupsQuery(PeopleScope.Everyone, null), None)).Value;
        Assert.Equal(["Carla Souza"], clean.Select(id => whole.Find(id).Name));

        // to a coordinator, nobody outside their units: not the name taken there, nor the HR list's name
        var theirs = await AlertsAsync(coordinator);
        Assert.Equal(["off_list"], theirs["Bia Reis"].Alerts);
        Assert.Null(theirs["Karla Sousa"].ListName);

        DeskWorld Asked(CompanyReach reach)
        {
            var world = new DeskWorld(reach);
            world.People.AddRange([new("Ana Lima", "ANA", "100", unit), new("Bia Reis", "BIA", null, Guid.NewGuid()), new("Davi Antigo", "300", "300", Guid.NewGuid())]);
            world.PutOnTheList("200", "Carla Souza");
            world.PutOnTheList("300", "Davi Melo", usedBy: Guid.NewGuid());
            world.PutOnTheList("100", "Ana Lima");
            foreach (var (name, registration) in new[] { ("Ana Lima", "100"), ("Carla Souza", "200"), ("Karla Sousa", "200"), ("Davi Melo", "300"), ("Edu Paz", "400") })
                world.Add(name, registration, unit);
            world.Add("Bia Reis", unit: unit, generated: true);
            world.Add("Fábio", unit: unit, login: "bia");
            return world;
        }

        static async Task<Dictionary<string, SignupWaiting>> AlertsAsync(DeskWorld world) =>
            (await world.List.HandleAsync(new ListSignupRequestsQuery(PeopleScope.Everyone, null, null, 0), None)).Value.Items.ToDictionary(item => item.Name);
    }

    [Fact]
    public async Task Without_a_list_nobody_is_off_it()
    {
        var world = new DeskWorld(CompanyReach.Administrator);
        world.Add("Edu Paz", "400");

        var queue = (await world.List.HandleAsync(new ListSignupRequestsQuery(PeopleScope.Everyone, null, null, 0), None)).Value;
        Assert.Empty(Assert.Single(queue.Items).Alerts);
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
    public async Task Who_is_on_the_HR_list_is_let_in_with_its_name_and_place_and_not_with_what_they_typed()
    {
        var world = new DeskWorld(CompanyReach.Administrator);
        var (typed, typedSector, unit, sector) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        world.PutOnTheList("100", "Maria das Graças Souza", unit, sector);
        world.PutOnTheList("200", "Ana Paula Lima");
        world.PutOnTheList("300", "Carla Reis", unit, sector);
        foreach (var (name, registration) in new[] { ("Maria Souza", "100"), ("Ana Lima", "200"), ("João Dias", "300") })
            world.Add(name, registration, typed, sector: typedSector);

        await world.Approve.HandleAsync(new ApproveSignupsCommand(world.Waiting.Select(request => request.Id).ToArray(), false), None);

        // the list says it all of Maria, only the name of Ana, and nothing of João, who gave the number of someone else
        Assert.Equal([("Maria das Graças Souza", unit, sector), ("Ana Paula Lima", typed, typedSector), ("João Dias", typed, typedSector)],
            world.Accounts.Select(account => (account.Person.Account.DisplayName.Value, account.Person.UnitId!.Value, account.Person.SectorId!.Value)));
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
        world.People.Add(new DeskWorld.Person("Outro", "100", "100", null));
        world.People.Add(new DeskWorld.Person("Outra", "BIA.REIS", null, null));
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
    public async Task Who_cannot_be_let_in_takes_no_place_from_who_can()
    {
        var world = new DeskWorld(CompanyReach.Administrator) { SeatsFull = new DomainError("tenant.people_limit.reached", "Sem vagas.", ErrorKind.Conflict), Room = 1 };
        world.People.Add(new DeskWorld.Person("Outro", "100", "100", null));
        var (taken, fits) = (world.Add("Ana Lima", "100"), world.Add("Bia Reis", "200"));

        var result = await world.Approve.HandleAsync(new ApproveSignupsCommand([taken.Id, fits.Id], false), None);

        Assert.Equal(1, result.Value.Done);
        Assert.Equal(taken.Id, Assert.Single(result.Value.Left).Id);
        Assert.Equal([fits.Id], world.Decided.Keys);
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
        world.Places.Units.Add(unit);
        world.DoorId = door;
        world.PutOnTheList("100", "Ana Lima");
        var ana = world.Add("Ana Lima", "100", unit, door, pictureVersion: "v9");
        world.Add("Bia Reis", "200");

        var queue = (await world.List.HandleAsync(new ListSignupRequestsQuery(PeopleScope.Everyone, null, null, 0), None)).Value;
        var clean = (await world.Clean.HandleAsync(new ListCleanSignupsQuery(PeopleScope.Everyone, null), None)).Value;
        var searched = (await world.List.HandleAsync(new ListSignupRequestsQuery(PeopleScope.Everyone, null, "  BIA ", 1), None)).Value;

        Assert.Equal((2, 1, true), (queue.Total, queue.Clean, queue.Listed));
        var first = queue.Items[0];
        Assert.Equal((ana.Id, "Obra Norte", "v9", true), (first.Id, first.Unit, first.PictureVersion, first.AtLogin));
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
