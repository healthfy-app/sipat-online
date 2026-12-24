using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Domain.Tenants;

/// <summary>Why more people do not fit in a company.</summary>
public static class CompanyPeopleLimitErrors
{
    /// <summary>The company has no room for the people being added.</summary>
    /// <param name="told">Whether who is adding may know the numbers: they are the company's, not a unit's.</param>
    public static DomainError Reached(int limit, int room, bool told = true) => new(CompanyPeopleLimit.ErrorCode,
        !told ? "A empresa chegou ao limite de acessos. Fale com o administrador."
        : room == 0 ? $"A empresa chegou ao limite de {Number(limit)} acessos contratados. Inative alguém ou fale com a SIPAT Online para aumentar."
        : $"Só {(room == 1 ? "resta 1 acesso" : $"restam {Number(room)} acessos")} dos {Number(limit)} contratados. Inative alguém ou fale com a SIPAT Online para aumentar.",
        ErrorKind.Conflict);

    private static string Number(int value) => value.ToString("N0", Portuguese.Culture);
}
