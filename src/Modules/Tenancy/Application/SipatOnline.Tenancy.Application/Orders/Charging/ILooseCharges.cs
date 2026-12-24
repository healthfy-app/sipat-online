using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Application.Orders.Charging;

/// <summary>
/// The charges of an order that are not the one it holds: made and never kept because the answer was lost, or replaced by
/// another and not taken back then. The boletos are the ones that matter most: the buyer does not see them, and the company
/// they are in the name of does, in its bank.
/// </summary>
public interface ILooseCharges
{
    /// <summary>
    /// Takes back every charge of the order that could still be paid but one (<paramref name="but"/>): the one that paid it, or
    /// the one it holds now. It does not throw, and a buyer who leaves does not stop it: one that stays and is paid is told to
    /// the operation (<see cref="IPaidTwiceAlarm"/>).
    /// </summary>
    Task TakeBackAsync(SiteOrder order, string? but);
}
