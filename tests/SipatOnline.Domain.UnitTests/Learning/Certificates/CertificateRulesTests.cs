using SipatOnline.Learning.Domain.Certificates;

namespace SipatOnline.Domain.UnitTests.Learning.Certificates;

public sealed class CertificateRulesTests
{
    [Fact]
    public void Extras_never_count_neither_their_time_nor_whether_they_were_watched()
    {
        Assert.True(CertificateRules.IsDone([(IsBonus: false, IsCompleted: true), (IsBonus: true, IsCompleted: false)]));
        Assert.False(CertificateRules.IsDone([(IsBonus: true, IsCompleted: true)]));
        Assert.Equal(60_000, CertificateRules.Duration([(IsBonus: false, Milliseconds: 60_000L), (IsBonus: true, Milliseconds: 30_000L)]));
    }

    [Theory]
    [InlineData(2, 2, 1000, true, true)]
    [InlineData(2, 1, 1000, true, false)]
    [InlineData(2, 2, 0, true, false)]
    [InlineData(2, 2, 1000, false, false)]
    [InlineData(0, 0, 1000, true, false)]
    public void A_training_gives_its_certificate_with_every_content_done_time_to_certify_and_out(
        int contents, int done, long duration, bool published, bool eligible) =>
        Assert.Equal(eligible, CertificateRules.IsEligible(contents, done, duration, published));

    [Fact]
    public void A_draft_has_nothing_to_certify_unless_a_certificate_was_issued()
    {
        Assert.True(CertificateRules.HasNothingToCertify(issued: false, published: false));
        Assert.False(CertificateRules.HasNothingToCertify(issued: true, published: false));
    }

    [Fact]
    public void The_contents_come_in_the_order_they_were_seen_once_each() =>
        Assert.Equal(["Dia 1", "Dia 2"], CertificateRules.Contents([
            (DayPosition: (int?)2, DayDate: (DateOnly?)null, CoursePosition: (int?)null, Title: "Dia 2"),
            (DayPosition: 1, DayDate: null, CoursePosition: null, Title: " Dia 1 "),
            (DayPosition: 3, DayDate: null, CoursePosition: null, Title: "Dia 1"),
            (DayPosition: 4, DayDate: null, CoursePosition: null, Title: "  ")]));

    [Fact]
    public void A_sample_video_makes_it_a_demonstration() =>
        Assert.True(CertificateRules.IsDemonstration(["r2:abc", "development:sample-1"]));
}
