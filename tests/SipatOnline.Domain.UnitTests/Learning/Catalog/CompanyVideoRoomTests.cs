using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Domain.UnitTests.Learning.Catalog;

/// <summary>The room a company has for its own videos.</summary>
public sealed class CompanyVideoRoomTests
{
    private const long Gigabyte = 1024L * 1024 * 1024;

    [Fact]
    public void It_is_20_GB_unless_the_operation_gave_another()
    {
        Assert.Equal(20 * Gigabyte, CompanyVideoQuota.For(null));
        Assert.Equal(20 * Gigabyte, CompanyVideoQuota.For(0));
        Assert.Equal(5, CompanyVideoQuota.For(5));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(2000, true)]
    [InlineData(2001, false)]
    public void The_operation_gives_from_1_to_2000_GB(int gigabytes, bool allowed)
    {
        Assert.Equal(allowed, CompanyVideoQuota.CanBe(gigabytes));
        Assert.Equal(gigabytes * Gigabyte, CompanyVideoQuota.InBytes(gigabytes));
    }

    [Fact]
    public void A_video_fits_up_to_the_last_byte()
    {
        var room = new CompanyVideoRoom(UsedBytes: 900, QuotaBytes: 1_000);

        Assert.True(room.Fits(100));
        Assert.False(room.Fits(101));
    }

    [Fact]
    public void What_is_missing_is_said_in_GB_the_brazilian_way() =>
        Assert.Contains("usa 1,5 GB de 20 GB", CompanyVideoQuota.Exceeded(Gigabyte * 3 / 2, 20 * Gigabyte), StringComparison.Ordinal);
}
