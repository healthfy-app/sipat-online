using SipatOnline.Learning.Infrastructure.Certificates.Archive;

namespace SipatOnline.IntegrationTests.Learning.Certificates;

/// <summary>The settings of the certificate worker. No database.</summary>
public sealed class CertificateArchiveTests
{
    [Fact]
    public void The_pace_of_the_worker_needs_a_pause_shorter_than_its_rounds()
    {
        Assert.True(new CertificateArchiveOptions().IsValid);
        Assert.False(new CertificateArchiveOptions { Pause = TimeSpan.Zero }.IsValid);
        Assert.False(new CertificateArchiveOptions { Pause = TimeSpan.FromHours(1) }.IsValid);
        Assert.False(new CertificateArchiveOptions { FullSweep = TimeSpan.FromMinutes(1) }.IsValid);
    }
}
