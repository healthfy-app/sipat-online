using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Domain.Market;

namespace SipatOnline.Tenancy.Application.Market;

/// <summary>What a company of the market may carry.</summary>
public static class MarketCompanyRules
{
    public const int MostEmployees = 1_000_000;
    public const int OldestYear = 1800;

    /// <summary>A company written to longer ago than this, with no answer noted, is one to write to again.</summary>
    public const int WaitingDays = 7;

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

    /// <summary>The two sizes the market counts, and the people each one has at work.</summary>
    private static readonly (MarketCompanySize Size, int From, int To)[] Sizes = [(MarketCompanySize.Small, 20, 99), (MarketCompanySize.Medium, 100, 499)];

    /// <summary>The size that goes with a number of people; a number out of the two sizes the market counts keeps none.</summary>
    public static MarketCompanySize SizeOf(int? employees)
    {
        foreach (var (size, from, to) in Sizes)
        {
            if (employees >= from && employees <= to) return size;
        }

        return MarketCompanySize.Unknown;
    }

    /// <summary>
    /// The sizes a filter by people lets through when a company says only its size: the ones whose people meet the range asked
    /// for, and the unknown one when the filter asks for it too.
    /// </summary>
    public static IReadOnlyList<MarketCompanySize> SizesWithin(int from, int to, bool unknown)
    {
        var within = Sizes.Where(size => from <= size.To && to >= size.From).Select(size => size.Size);
        return unknown ? [.. within, MarketCompanySize.Unknown] : [.. within];
    }

    private static bool Holds(MarketFigures figures, int year) =>
        (figures.Activity is null or (>= 100_000 and <= 9_999_999))
        && (figures.Capital is null or >= 0)
        && (figures.OpenedIn is null || (figures.OpenedIn >= OldestYear && figures.OpenedIn <= year))
        && (figures.Employees is null or (>= 1 and <= MostEmployees));

    /// <summary>The company as it is kept, or what is wrong with it. It always says where it was read.</summary>
    public static Result<MarketCompany> Check(RegisterMarketCompanyCommand command, DateTimeOffset now)
    {
        var name = Optional(command.Name);
        if (name is null || name.Length > MarketCompanyLengths.Name) return Result<MarketCompany>.Failure(TenancyErrors.MarketNameInvalid);
        if (command.CityCode is < FirstCityCode or > LastCityCode) return Result<MarketCompany>.Failure(TenancyErrors.CityInvalid);
        if (!Enum.TryParse<MarketCompanySize>(command.Size, ignoreCase: true, out var size) || !Enum.IsDefined(size))
            return Result<MarketCompany>.Failure(TenancyErrors.MarketSizeInvalid);

        var source = Optional(command.Source);
        if (source is null || source.Length > MarketCompanyLengths.Source) return Result<MarketCompany>.Failure(TenancyErrors.MarketSourceInvalid);
        var sourceUrl = Optional(command.SourceUrl);
        if (sourceUrl is not null && (sourceUrl.Length > MarketCompanyLengths.SourceUrl || !IsWebAddress(sourceUrl)))
            return Result<MarketCompany>.Failure(TenancyErrors.MarketSourceUrlInvalid);

        var contact = Optional(command.Contact);
        var note = Optional(command.Note);
        var address = Optional(command.Address);
        if (contact?.Length > MarketCompanyLengths.Contact || note?.Length > MarketCompanyLengths.Note || address?.Length > PlaceText.AddressLength)
            return Result<MarketCompany>.Failure(TenancyErrors.MarketTextTooLong);

        var figures = command.Figures ?? new MarketFigures();
        if (!Holds(figures, now.Year)) return Result<MarketCompany>.Failure(TenancyErrors.MarketFiguresInvalid);
        if (figures.Employees is not null) size = SizeOf(figures.Employees);

        return Result<MarketCompany>.Success(new MarketCompany(Guid.CreateVersion7(), now, name, command.CityCode, size, contact, source, sourceUrl, note, address, figures));
    }

    /// <summary>A reference's address opens in the browser, so it is an http or https one and nothing else.</summary>
    public static bool IsWebAddress(string text) =>
        Uri.TryCreate(text, UriKind.Absolute, out var address) && (address.Scheme == Uri.UriSchemeHttp || address.Scheme == Uri.UriSchemeHttps);
}
