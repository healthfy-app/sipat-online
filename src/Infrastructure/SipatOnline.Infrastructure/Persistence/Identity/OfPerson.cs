namespace SipatOnline.Infrastructure.Persistence.Identity;

/// <summary>A row of a list of people: what is said of someone, and who they are. An account that is gone has no name, and its row stays.</summary>
public sealed class OfPerson<TFact>
{
    public required TFact Fact { get; init; }

    public string? Name { get; init; }

    public string? Login { get; init; }

    public string? Unit { get; init; }

    public string? Sector { get; init; }

    public string? Company { get; init; }
}
