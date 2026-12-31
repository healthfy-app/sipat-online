using SipatOnline.Learning.Domain.Audiences;

namespace SipatOnline.Domain.UnitTests.Learning.Audiences;

public sealed class AudiencePeopleTests
{
    private static readonly Guid Minas = Guid.NewGuid(), Bahia = Guid.NewGuid(), Hr = Guid.NewGuid();

    [Fact]
    public void Who_is_left_out_only_for_lack_of_a_unit_or_sector_is_told_apart()
    {
        PlacedPerson receives = At(Minas, Hr), elsewhere = At(Bahia, Hr), withoutUnit = At(null, Hr), withoutSector = At(Bahia, null);

        var found = AudiencePeople.Of(new TrainingAudience([new(Minas, null)]), [receives, elsewhere, withoutUnit, withoutSector]);

        Assert.Equal([receives], found.Receiving);
        Assert.Equal([withoutUnit, withoutSector], found.LeftOutUnplaced);
        Assert.Equal(new AudienceCount(1, 2), found.Count);
    }

    [Fact]
    public void The_whole_company_leaves_nobody_out()
    {
        var found = AudiencePeople.Of(TrainingAudience.Everyone, [At(Minas, Hr), At(null, null)]);

        Assert.Equal(new AudienceCount(2, 0), found.Count);
    }

    private static PlacedPerson At(Guid? unit, Guid? sector) => new(Guid.NewGuid(), unit, sector);
}
