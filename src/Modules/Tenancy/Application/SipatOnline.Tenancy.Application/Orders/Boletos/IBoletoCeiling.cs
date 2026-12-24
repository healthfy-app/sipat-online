namespace SipatOnline.Tenancy.Application.Orders.Boletos;

/// <summary>
/// How many boletos are issued in a stretch of time: by the whole site, and by whoever asks from one address. A boleto is
/// registered in the name of the CNPJ that was typed, and shows up in that company's bank: nobody may issue them by the
/// hundred against somebody else.
/// </summary>
public interface IBoletoCeiling
{
    /// <summary>Takes one out of the stretch for the address the request came from; false when the address, or the site, has none left.</summary>
    bool TryTake(string? address);
}
