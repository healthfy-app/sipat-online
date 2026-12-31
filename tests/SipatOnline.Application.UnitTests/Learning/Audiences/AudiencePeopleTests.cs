using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Users;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Audiences;
using SipatOnline.Learning.Domain.Audiences;

namespace SipatOnline.Application.UnitTests.Learning.Audiences;

/// <summary>Who is behind the two numbers said before a training is published.</summary>
public sealed class AudiencePeopleTests
{
    private static readonly Guid Company = Guid.NewGuid(), Minas = Guid.NewGuid(), Bahia = Guid.NewGuid(), Hr = Guid.NewGuid();
    private readonly FakeAudiences people = new();

    public AudiencePeopleTests()
    {
        people.Add("Ana", Minas, Hr);
        people.Add("Bruno", Minas, null);
        people.Add("Caio", Bahia, Hr);
        people.Add("Dora", null, Hr);
        people.Add("Eva", Bahia, null);
    }

    [Fact]
    public async Task Each_number_opens_as_many_as_it_says()
    {
        AudienceTarget[] minas = [new(Minas, null)];

        Assert.Equal(new AudienceCount(2, 2), await CountAsync(CompanyReach.Administrator, minas));
        Assert.Equal(["Ana", "Bruno"], await NamesAsync(CompanyReach.Administrator, minas, leftOut: false));
        Assert.Equal(["Dora", "Eva"], await NamesAsync(CompanyReach.Administrator, minas, leftOut: true));
    }

    [Fact]
    public async Task A_coordinator_has_only_their_own_people()
    {
        var bahia = CompanyReach.Coordinator([Bahia]);

        Assert.Equal(new AudienceCount(2, 0), await CountAsync(bahia, []));
        Assert.Equal(["Caio", "Eva"], await NamesAsync(bahia, [], leftOut: false));
        Assert.Empty(await NamesAsync(bahia, [new(Minas, null), new(Bahia, null)], leftOut: true));
    }

    private async Task<AudienceCount> CountAsync(CompanyReach reach, AudienceTarget[] targets) =>
        (await new CountTrainingAudience(new FakeTenantContext(Company), Finding(reach)).HandleAsync(new(targets), default)).Value;

    private async Task<string[]> NamesAsync(CompanyReach reach, AudienceTarget[] targets, bool leftOut)
    {
        var listed = await new ListAudiencePeople(new FakeTenantContext(Company), Finding(reach), people)
            .HandleAsync(new(targets, leftOut, ListAsked.Of(null, null, null, null, null)), default);
        return listed.Value.Items.Select(person => person.Person).ToArray();
    }

    private AudienceFinding Finding(CompanyReach reach) => new(people, new FakeCompanyReach(reach));
}
