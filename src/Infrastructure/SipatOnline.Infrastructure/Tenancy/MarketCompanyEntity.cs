namespace SipatOnline.Infrastructure.Tenancy;

/// <summary>A company of the market, as the operation wrote it down: a pin on its map, with a contact and a reference.</summary>
public sealed class MarketCompanyEntity
{
    public Guid Id { get; set; }

    public DateTimeOffset RegisteredAt { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>The IBGE code of the city, seven digits.</summary>
    public int CityCode { get; set; }

    /// <summary>0 is small (20 to 99 people), 1 is medium (100 to 499), 2 is not known.</summary>
    public int Size { get; set; }

    /// <summary>An e-mail or a telephone, as it was published.</summary>
    public string? Contact { get; set; }

    /// <summary>Where the information was read, written as a reference.</summary>
    public string Source { get; set; } = string.Empty;

    public string? SourceUrl { get; set; }

    public string? Note { get; set; }

    public string? Address { get; set; }
}
