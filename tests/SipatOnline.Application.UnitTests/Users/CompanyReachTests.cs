using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Application.UnitTests.Users;

/// <summary>The rule of the levels, cell by cell: who touches whom, and which people and trainings each one reaches.</summary>
public sealed class CompanyReachTests
{
    private static readonly Guid VilaVelha = Guid.NewGuid();
    private static readonly Guid Serra = Guid.NewGuid();
    private static readonly CompanyReach Coordinator = CompanyReach.Coordinator([VilaVelha]);

    public static TheoryData<CompanyLevel, CompanyLevel, bool, bool, AccountPower> Table => new()
    {
        // who acts, on whom, of the unit of who acts, themselves -> what they may
        { CompanyLevel.Operation, CompanyLevel.Collaborator, true, false, AccountPower.Account },
        { CompanyLevel.Operation, CompanyLevel.Coordinator, false, false, AccountPower.Account },
        { CompanyLevel.Operation, CompanyLevel.Administrator, false, false, AccountPower.Account },
        { CompanyLevel.Administrator, CompanyLevel.Collaborator, false, false, AccountPower.Account },
        { CompanyLevel.Administrator, CompanyLevel.Coordinator, false, false, AccountPower.Account },
        { CompanyLevel.Administrator, CompanyLevel.Administrator, false, false, AccountPower.Record },
        { CompanyLevel.Administrator, CompanyLevel.Administrator, true, true, AccountPower.Record },
        { CompanyLevel.Coordinator, CompanyLevel.Collaborator, true, false, AccountPower.Account },
        { CompanyLevel.Coordinator, CompanyLevel.Coordinator, true, false, AccountPower.See },
        { CompanyLevel.Coordinator, CompanyLevel.Administrator, true, false, AccountPower.See },
        { CompanyLevel.Coordinator, CompanyLevel.Coordinator, true, true, AccountPower.See },
        // of another unit it is as if they did not exist, whoever they are
        { CompanyLevel.Coordinator, CompanyLevel.Collaborator, false, false, AccountPower.None },
        { CompanyLevel.Coordinator, CompanyLevel.Coordinator, false, false, AccountPower.None },
        { CompanyLevel.Coordinator, CompanyLevel.Administrator, false, false, AccountPower.None },
        { CompanyLevel.Coordinator, CompanyLevel.Coordinator, false, true, AccountPower.None },
        { CompanyLevel.Collaborator, CompanyLevel.Collaborator, true, false, AccountPower.None },
        { CompanyLevel.Collaborator, CompanyLevel.Collaborator, true, true, AccountPower.None }
    };

    [Theory]
    [MemberData(nameof(Table))]
    public void Over_SaysWhoTouchesWhom(CompanyLevel acting, CompanyLevel other, bool sameUnit, bool self, AccountPower power) =>
        Assert.Equal(power, Of(acting).Over(other, sameUnit ? VilaVelha : Serra, self));

    [Fact]
    public void Over_WhoHasNoUnitIsOfTheAdministration()
    {
        Assert.Equal(AccountPower.None, Coordinator.Over(CompanyLevel.Collaborator, null, self: false));
        Assert.Equal(AccountPower.Account, CompanyReach.Administrator.Over(CompanyLevel.Collaborator, null, self: false));
    }

    [Fact]
    public void ACoordinatorOfNoUnitIsACollaborator()
    {
        var reach = CompanyReach.Coordinator([]);

        Assert.Equal(CompanyLevel.Collaborator, reach.Level);
        Assert.False(reach.Manages);
        Assert.False(reach.WholeCompany);
    }

    [Fact]
    public void Narrow_TheAdministrationGetsWhatItAsksFor()
    {
        Assert.True(CompanyReach.Administrator.Narrow(PeopleScope.Everyone).IsEveryone);
        Assert.True(CompanyReach.Operation.Narrow(PeopleScope.Unplaced).OnlyUnplaced);
        Assert.Equal([Serra], CompanyReach.Administrator.Narrow(PeopleScope.Of([Serra])).Units!);
    }

    [Fact]
    public void Narrow_ACoordinatorGetsOnlyTheirUnitsWhateverIsAsked()
    {
        Assert.Equal([VilaVelha], Coordinator.Narrow(PeopleScope.Everyone).Units!);
        Assert.Equal([VilaVelha], Coordinator.Narrow(PeopleScope.Of([VilaVelha, Serra])).Units!);
        Assert.Empty(Coordinator.Narrow(PeopleScope.Of([Serra])).Units!);
        Assert.Empty(Coordinator.Narrow(PeopleScope.Unplaced).Units!);
    }

    [Fact]
    public void Narrow_ACollaboratorGetsNobody() => Assert.Empty(CompanyReach.Collaborator.Narrow(PeopleScope.Everyone).Units!);

    public static TheoryData<Guid?[], bool, bool> Trainings => new()
    {
        // the groups of the training (none is the whole company; a group without a unit is a sector of every unit) -> seen, theirs
        { [VilaVelha], true, true },
        { [VilaVelha, VilaVelha], true, true },
        { [VilaVelha, Serra], true, false },
        { [], true, false },
        { [null], true, false },
        { [VilaVelha, null], true, false },
        { [Serra], false, false }
    };

    [Theory]
    [MemberData(nameof(Trainings))]
    public void Training_OnlyWhatIsOnlyOfTheirUnitsIsTheCoordinators(Guid?[] groups, bool seen, bool theirs)
    {
        Assert.Equal(seen, Coordinator.Sees(groups));
        Assert.Equal(theirs, Coordinator.Owns(groups));
        Assert.True(CompanyReach.Administrator.Sees(groups));
        Assert.True(CompanyReach.Administrator.Owns(groups));
        Assert.False(CompanyReach.Collaborator.Sees(groups));
        Assert.False(CompanyReach.Collaborator.Owns(groups));
    }

    [Fact]
    public void ACoordinatorOfTwoUnitsOwnsWhatIsOfBoth()
    {
        var reach = CompanyReach.Coordinator([VilaVelha, Serra]);

        Assert.True(reach.Owns([VilaVelha, Serra]));
        Assert.False(reach.Owns([]));
        Assert.True(reach.Covers(Serra));
        Assert.False(reach.Covers(null));
    }

    private static CompanyReach Of(CompanyLevel level) => level switch
    {
        CompanyLevel.Operation => CompanyReach.Operation,
        CompanyLevel.Administrator => CompanyReach.Administrator,
        CompanyLevel.Coordinator => Coordinator,
        _ => CompanyReach.Collaborator
    };

    [Fact]
    public void The_manager_of_a_partner_sees_the_administrators_and_changes_nobody_above_a_collaborator()
    {
        var partner = CompanyReach.PartnerManager;

        Assert.True(partner.WholeCompany);
        Assert.True(partner.ForPartner);
        Assert.Equal(AccountPower.See, partner.Over(CompanyLevel.Administrator, null, self: false));
        Assert.Equal(AccountPower.Account, partner.Over(CompanyLevel.Collaborator, null, self: false));
        Assert.Equal(AccountPower.Account, partner.Over(CompanyLevel.Coordinator, Serra, self: false));
        Assert.False(CompanyReach.Administrator.ForPartner);
    }
}
