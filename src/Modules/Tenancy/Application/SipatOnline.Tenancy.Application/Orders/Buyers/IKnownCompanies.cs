namespace SipatOnline.Tenancy.Application.Orders.Buyers;

/// <summary>
/// The customers who bought on the site before, by the CNPJ of who bought: what tells the checkout, and the operation, that a
/// buyer has a company already.
/// </summary>
public interface IKnownCompanies
{
    /// <summary>
    /// The paid orders of these CNPJs, as kept (the 14 characters without the punctuation), whose company, the one they opened
    /// or renew, is there, on and not a demonstration.
    /// </summary>
    Task<IReadOnlyList<KnownOrder>> OfAsync(IReadOnlyCollection<string> cnpjs, CancellationToken cancellationToken);
}
