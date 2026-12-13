using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Market;

/// <summary>What a company of the market may carry. The database keeps the same lengths.</summary>
public static class MarketCompanyRules
{
    public const int NameLength = 200;
    public const int ContactLength = 200;
    public const int SourceLength = 500;
    public const int SourceUrlLength = 500;
    public const int NoteLength = 500;

    /// <summary>How many companies the screen reads at a time.</summary>
    public const int Page = 30;

    /// <summary>The first city code of a state is its two digits followed by five zeros.</summary>
    public const int CitiesOfState = 100_000;

    /// <summary>How many one request may bring.</summary>
    public const int Batch = 500;

    // an IBGE city code has seven digits and starts with its state's two: 11 (Rondônia) to 53 (Distrito Federal)
    public const int FirstCityCode = CityCodes.First;
    public const int LastCityCode = CityCodes.Last;

    public static string? Optional(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    /// <summary>The company as it is kept, or what is wrong with it. It always says where it was read.</summary>
    public static Result<MarketCompany> Check(RegisterMarketCompanyCommand command, DateTimeOffset now)
    {
        var name = Optional(command.Name);
        if (name is null || name.Length > NameLength) return Result<MarketCompany>.Failure(TenancyErrors.MarketNameInvalid);
        if (command.CityCode is < FirstCityCode or > LastCityCode) return Result<MarketCompany>.Failure(TenancyErrors.CityInvalid);
        if (!Enum.TryParse<MarketCompanySize>(command.Size, ignoreCase: true, out var size) || !Enum.IsDefined(size))
            return Result<MarketCompany>.Failure(TenancyErrors.MarketSizeInvalid);

        var source = Optional(command.Source);
        if (source is null || source.Length > SourceLength) return Result<MarketCompany>.Failure(TenancyErrors.MarketSourceInvalid);
        var sourceUrl = Optional(command.SourceUrl);
        if (sourceUrl is not null && (sourceUrl.Length > SourceUrlLength || !IsWebAddress(sourceUrl)))
            return Result<MarketCompany>.Failure(TenancyErrors.MarketSourceUrlInvalid);

        var contact = Optional(command.Contact);
        var note = Optional(command.Note);
        var address = Optional(command.Address);
        if (contact?.Length > ContactLength || note?.Length > NoteLength || address?.Length > PlaceText.AddressLength)
            return Result<MarketCompany>.Failure(TenancyErrors.MarketTextTooLong);

        return Result<MarketCompany>.Success(new MarketCompany(Guid.CreateVersion7(), now, name, command.CityCode, size, contact, source, sourceUrl, note, address));
    }

    /// <summary>A reference's address opens in the browser, so it is an http or https one and nothing else.</summary>
    public static bool IsWebAddress(string text) =>
        Uri.TryCreate(text, UriKind.Absolute, out var address) && (address.Scheme == Uri.UriSchemeHttp || address.Scheme == Uri.UriSchemeHttps);
}
