using SipatOnline.Learning.Domain.Audiences;

namespace SipatOnline.Domain.UnitTests.Learning.Audiences;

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
}
