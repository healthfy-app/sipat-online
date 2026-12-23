using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Visits;

/// <summary>The refusal of a company to who is not of it: the same whether it does not exist, is turned off or is another partner's.</summary>
public static class VisitErrors
{
    public static DomainError CompanyNotFound { get; } = new("tenant.visit.not_found", "Empresa ativa não encontrada.", ErrorKind.NotFound);
}
