namespace SipatOnline.Tenancy.Application.Finance;

/// <summary>Where a sale came from.</summary>
public enum FinanceSaleOrigin
{
    /// <summary>Made outside the site and written down by the operation, which may change it.</summary>
    Direct = 0,

    /// <summary>Paid on the site; it follows the order and nobody edits it here.</summary>
    Site = 1,
}
