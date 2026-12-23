using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Domain.Finance;

namespace SipatOnline.Tenancy.Application.Finance;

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
        if (terms.Value <= 0 || terms.Value > MaximumValue || decimal.Round(terms.Value, 2) != terms.Value) return FinanceErrors.ValueInvalid;
        if (terms.People is < 1 or > MaximumPeople) return FinanceErrors.PeopleInvalid;
        if (terms.Day < FirstDay || terms.Day > today.AddYears(YearsAhead)) return FinanceErrors.DayInvalid;
        if (terms.Received && terms.Day > today) return FinanceErrors.ReceivedAhead;
        return Note(terms.Note) is { Length: > DirectSaleLengths.Note } ? FinanceErrors.NoteTooLong : null;
    }

    /// <summary>The note as it is kept: without the spaces around it, and none at all when it says nothing.</summary>
    public static string? Note(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
