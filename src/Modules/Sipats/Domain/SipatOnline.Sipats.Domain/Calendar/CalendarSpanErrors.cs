using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Sipats.Domain.Calendar;

/// <summary>Every refusal of the months a calendar is asked for: its code, its message and the kind of answer it gets.</summary>
public static class CalendarSpanErrors
{
    public static DomainError MonthsInvalid { get; } =
        new("sipat.calendar.months", $"O calendário mostra de 1 a {CalendarSpan.MaximumMonths} meses por vez.");

    public static DomainError FromInvalid { get; } =
        new("sipat.calendar.from", $"Escolha um mês entre {CalendarSpan.FirstYear} e {CalendarSpan.LastYear}.");
}
