using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Sipats.Application.Calendar;

/// <summary>What the operation's calendar answers when it cannot be shown.</summary>
public static class SipatCalendarErrors
{
    public static DomainError Forbidden { get; } =
        new("sipat.calendar.forbidden", "Somente a operação pode ver o calendário de treinamentos.", ErrorKind.Forbidden);

    public static DomainError CompanyNotFound { get; } =
        new("sipat.calendar.company_not_found", "Esta empresa não tem treinamento no calendário.", ErrorKind.NotFound);
}
