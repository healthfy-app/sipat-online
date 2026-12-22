using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Audiences;

namespace SipatOnline.Application.UnitTests.Learning;

public sealed class AudienceRulesTests
{
    private static readonly Guid Minas = Guid.NewGuid(), Bahia = Guid.NewGuid(), Hr = Guid.NewGuid();

    [Fact]
    public void A_whole_unit_says_it_all_and_empty_or_repeated_groups_go()
    {
        var tidy = AudienceRules.Tidy([new(Minas, null), new(Minas, Hr), new(null, null), new(Bahia, Hr), new(Bahia, Hr)]);

        Assert.Equal([new AudienceTarget(Minas, null), new AudienceTarget(Bahia, Hr)], tidy);
    }

    [Fact]
    public void Only_groups_the_training_did_not_name_are_new()
    {
        var before = new TrainingAudience([new(Minas, null)]);
        AudienceTarget[] wanted = [new(Minas, Hr), new(Bahia, null)];

        Assert.Equal([Bahia], AudienceRules.NewUnits(wanted, before));
        Assert.Equal([Hr], AudienceRules.NewSectors(wanted, before));
    }

    [Fact]
    public void People_left_out_only_for_lack_of_a_unit_or_sector_are_counted_apart()
    {
        var audience = new TrainingAudience([new(Minas, null)]);
        PlacedPerson[] people = [new(Minas, Hr), new(Bahia, Hr), new(null, Hr), new(Bahia, null)];

        Assert.Equal(new AudienceCount(1, 2), AudienceRules.Count(audience, people));
    }
}
