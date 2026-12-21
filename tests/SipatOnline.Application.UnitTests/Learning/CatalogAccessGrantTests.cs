using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Application.UnitTests.Learning;

public sealed class CatalogAccessGrantTests
{
    [Fact]
    public void A_grant_covers_only_what_was_let_in_and_only_on_that_id()
    {
        var grant = new CatalogAccessGrant();
        var training = Guid.NewGuid();
        grant.Grant(CatalogPermission.TrainingGrid, training);

        Assert.True(grant.Covers(CatalogPermission.TrainingGrid, training));
        Assert.False(grant.Covers(CatalogPermission.TrainingGrid, Guid.NewGuid()));
        Assert.False(grant.Covers(CatalogPermission.TrainingDetails, training));
        Assert.False(grant.Covers(CatalogPermission.SendVideos, training));
    }

    [Fact]
    public void Nothing_is_covered_without_an_id_or_without_a_grant()
    {
        var grant = new CatalogAccessGrant();

        Assert.False(grant.Covers(CatalogPermission.SendVideos, Guid.NewGuid()));
        grant.Grant(CatalogPermission.SendVideos, Guid.NewGuid());
        Assert.False(grant.Covers(CatalogPermission.SendVideos, null));
    }
}
