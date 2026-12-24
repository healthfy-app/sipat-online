using SipatOnline.Tenancy.Application.Finance;

namespace SipatOnline.Tenancy.Endpoints.Finance;

/// <summary>A sale in a company's line of the finance page.</summary>
internal sealed record FinanceSaleAnswer(Guid Id, string Origin, DateOnly Day, decimal Value, int People, bool Received, string? Note, string? Number)
{
    public static FinanceSaleAnswer Of(FinanceSale sale) =>
        new(sale.Id, sale.Origin.ToString(), sale.Day, sale.Value, sale.People, sale.Received, sale.Note, sale.Number);
}
