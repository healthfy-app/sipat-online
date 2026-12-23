using SipatOnline.Identity.Domain.Users;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.DevelopmentData.Demo;

/// <summary>The demonstration: its companies, their two participants each, the library and what each company has published.</summary>
public sealed class DemoPresentationSeed(
    DemoCompanies companies, DevelopmentParticipants participants, DemoLibrary library, DemoTrainings trainings,
    DemoPresentationOptions options, SampleParticipantOptions account) : IDatabaseSeed
{
    private static readonly (string Login, string Name)[] People = [("maria.jose", "Maria José Oliveira"), ("jose.maria", "José Maria Santos")];

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        if (!options.Enabled) return;
        if (account.Password is not { Length: > 0 } password)
            throw new InvalidOperationException("A demo presentation requires the configured local development participant password.");
        if (options.VideoSizeBytes <= 0) throw new InvalidOperationException("The shared demo video must have a positive file size.");

        var people = new Dictionary<Guid, List<Guid>>();
        foreach (var company in await companies.EnsureAsync(cancellationToken))
        {
            people[company] = [];
            foreach (var (login, name) in People)
                people[company].Add(await participants.EnsureAsync(
                    company, LoginIdentifier.Create(login).OrThrow(), DisplayName.Create(name).OrThrow(), password, cancellationToken));
        }

        await library.EnsureAsync(cancellationToken);
        foreach (var (company, who) in people) await trainings.EnsureAsync(company, who, cancellationToken);
    }
}
