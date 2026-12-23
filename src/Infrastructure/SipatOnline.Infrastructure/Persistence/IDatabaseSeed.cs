namespace SipatOnline.Infrastructure.Persistence;

/// <summary>
/// Something the database starts with, put there right after the migrations. The seeds run one after the other, in the order
/// they were registered (the company before its administrator). They run before every new version goes up, so each one
/// leaves alone what is already there.
/// </summary>
public interface IDatabaseSeed
{
    Task SeedAsync(CancellationToken cancellationToken);
}
