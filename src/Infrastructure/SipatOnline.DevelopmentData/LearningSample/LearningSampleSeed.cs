using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SipatOnline.DevelopmentData.Demo;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Configuration;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.DevelopmentData.LearningSample;

/// <summary>A participant with something to watch in the first company, unless the demonstration, which has its own, is on.</summary>
public sealed class LearningSampleSeed(
    SampleParticipant participant, SampleTraining training, LearningSampleOptions sample, DemoPresentationOptions demo,
    IOptions<TenantRuntimeOptions> firstCompany, ILogger<LearningSampleSeed> logger) : IDatabaseSeed
{
    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        if (!sample.DevelopmentSampleEnabled || demo.Enabled) return;
        if (!participant.IsConfigured)
        {
            logger.LogWarning("The development learning profile was not seeded because {Section} is not fully configured.", SampleParticipantOptions.SectionName);
            return;
        }

        var companyId = firstCompany.Value.Id;
        await training.EnsureAsync(companyId, await participant.EnsureAsync(companyId, cancellationToken), cancellationToken);
    }
}
