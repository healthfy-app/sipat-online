namespace SipatOnline.Tenancy.Application.Finance;

/// <summary>How the history writes what the operation did to a sale it wrote down. The line is of no company: the finance is the platform's own.</summary>
public static class FinanceAuditActions
{
    public const string Subject = "direct_sale";

    public const string SaleRegistered = "finance.sale.registered";
    public const string SaleChanged = "finance.sale.changed";
    public const string SaleRemoved = "finance.sale.removed";
}
