using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Domain.Finance;

/// <summary>How far a sale written by hand may go: its value, its people, its day and its note.</summary>
public static class DirectSaleRules
{
    public const decimal MaximumValue = 9_999_999.99m;

    public const int MaximumPeople = CompanyPeopleLimit.Maximum;

    /// <summary>How many years ahead a sale still to come in may be due, and how far the report looks.</summary>
    public const int YearsAhead = 5;

    /// <summary>Nothing was sold before the platform existed.</summary>
    public static DateOnly FirstDay { get; } = new(2020, 1, 1);

    /// <summary>The first thing wrong with the terms, or null. A sale that came in cannot be dated ahead of today.</summary>
    public static DomainError? Refusal(DirectSaleTerms terms, DateOnly today)
    {
        if (terms.Value <= 0 || terms.Value > MaximumValue || decimal.Round(terms.Value, 2) != terms.Value) return DirectSaleErrors.ValueInvalid;
        if (terms.People is < 1 or > MaximumPeople) return DirectSaleErrors.PeopleInvalid;
        if (terms.Day < FirstDay || terms.Day > today.AddYears(YearsAhead)) return DirectSaleErrors.DayInvalid;
        if (terms.Received && terms.Day > today) return DirectSaleErrors.ReceivedAhead;
        return PlaceText.Clean(terms.Note) is { Length: > DirectSaleLengths.Note } ? DirectSaleErrors.NoteTooLong : null;
    }
}
