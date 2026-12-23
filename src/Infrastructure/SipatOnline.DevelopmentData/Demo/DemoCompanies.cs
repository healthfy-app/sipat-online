using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SipatOnline.Infrastructure.Configuration;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Tenancy;

namespace SipatOnline.DevelopmentData.Demo;

/// <summary>The companies of the demonstration. The first one is the company the settings name.</summary>
public sealed class DemoCompanies(PlatformDbContext db, IOptions<TenantRuntimeOptions> firstCompany, TimeProvider clock)
{
    private static readonly DemoCompany[] All =
    [
        new("microsoft-demo", "Microsoft", "#14694b"),
        new("google-demo", "Google", "#4285f4"),
        new("amazon-demo", "Amazon", "#232f3e"),
        new("apple-demo", "Apple", "#444444"),
        new("meta-demo", "Meta", "#0866ff"),
        new("oracle-demo", "Oracle", "#c74634"),
        new("ibm-demo", "IBM", "#1261fe"),
        new("netflix-demo", "Netflix", "#e50914"),
        new("adobe-demo", "Adobe", "#eb1000"),
        new("salesforce-demo", "Salesforce", "#1798c1")
    ];

    public async Task<IReadOnlyList<Guid>> EnsureAsync(CancellationToken token)
    {
        var configured = firstCompany.Value;
        if (configured.Key != All[0].Key || configured.Name != All[0].Name)
            throw new InvalidOperationException("The local presentation tenant must be configured as Microsoft before seeding.");

        var ids = new List<Guid>(All.Length);
        foreach (var company in All)
        {
            var id = company == All[0] ? configured.Id : DemoIds.Company(company.Key);
            await EnsureAsync(id, company, token);
            ids.Add(id);
        }

        await db.SaveChangesAsync(token);
        return ids;
    }

    private async Task EnsureAsync(Guid id, DemoCompany company, CancellationToken token)
    {
        var stored = await db.Tenants.AsNoTracking().Where(item => item.Id == id || item.Key == company.Key)
            .Select(item => new { item.Id, item.Key, item.Name }).ToListAsync(token);
        if (stored.Exists(item => item.Id == id && (item.Key != company.Key || item.Name != company.Name)))
            throw new InvalidOperationException($"The configured demo company {company.Key} conflicts with stored data.");
        if (stored.Exists(item => item.Id != id)) throw new InvalidOperationException($"The demo company key {company.Key} is already in use.");
        if (stored.Count > 0) return;
        db.Tenants.Add(new TenantEntity
        {
            Id = id,
            Key = company.Key,
            Name = company.Name,
            PrimaryColor = company.PrimaryColor,
            SecondaryColor = "#FFFFFF",
            CreatedAt = clock.GetUtcNow(),
            IsActive = true
        });
    }
}
