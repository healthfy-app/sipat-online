namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// The boletos that were issued and never reached their order, because the line to pay them took too long or the answer was
/// lost. The buyer does not see them, and the company they are in the name of does, in its bank: they can be paid.
/// </summary>
public interface ILooseBoletos
{
    /// <summary>Whether the next boleto of the order was already asked for: asking again is not one more.</summary>
    bool IsAsked(SiteOrder order);

    /// <summary>
    /// Takes back the ones of the order; false while one that is known to exist may still be paid, and then nothing else may
    /// charge for it. It does not throw, and a buyer who leaves does not stop it.
    /// </summary>
    Task<bool> TakeBackAsync(SiteOrder order);
}
