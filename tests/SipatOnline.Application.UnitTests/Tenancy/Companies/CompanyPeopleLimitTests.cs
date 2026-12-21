using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Application.UnitTests.Tenancy.Companies;

public sealed class CompanyPeopleLimitTests
{
    [Fact]
    public void A_limit_lowered_under_who_is_in_leaves_no_room_and_takes_nobody_out() =>
        Assert.Equal(0, CompanyPeopleLimit.Room(10, 12));

    [Theory]
    [InlineData(3, false)]
    [InlineData(4, true)]
    [InlineData(0, false)]
    public void More_people_than_the_room_left_are_refused(int adding, bool refused)
    {
        var refusal = CompanyPeopleLimit.Refusal(10, 7, adding);

        Assert.Equal(refused, refusal is not null);
        if (refusal is not null) Assert.Equal(CompanyPeopleLimit.ErrorCode, refusal.Code);
    }

    [Fact]
    public void Who_may_not_know_the_numbers_is_not_told_them() =>
        Assert.DoesNotContain("10", CompanyPeopleLimit.Refusal(10, 10, 1, told: false)!.Message, StringComparison.Ordinal);
}
