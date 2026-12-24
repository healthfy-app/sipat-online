namespace SipatOnline.Application.UnitTests.Tenancy.Orders;

/// <summary>
/// The two companies the renewal tests start from: one closed and one still open.
/// </summary>
public abstract class RenewalCases
{
    /// <summary>Closed since the first of December; today is the ninth.</summary>
    protected static readonly DateOnly Closed = new(2026, 12, 1);

    /// <summary>Still open until the twentieth.</summary>
    protected static readonly DateOnly Open = new(2026, 12, 20);
}
