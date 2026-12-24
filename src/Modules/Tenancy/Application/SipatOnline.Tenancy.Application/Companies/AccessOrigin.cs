namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>Where a change of a company's last open day came from. The database keeps the numbers: none of them changes.</summary>
public enum AccessOrigin
{
    /// <summary>The operation, by hand.</summary>
    Operation = 0,

    /// <summary>The purchase that opened the company.</summary>
    Purchase = 1,

    /// <summary>Another SIPAT, which opened the company again or took its day further.</summary>
    Renewal = 2,

    /// <summary>A renewal undone: the company went back to the day it had.</summary>
    RenewalUndone = 3,

    /// <summary>A renewal undone after something else had changed the company: only its own days were taken back.</summary>
    RenewalDaysTaken = 4,
}
