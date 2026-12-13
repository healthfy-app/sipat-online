namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// The addresses of the portals: where a company's answers, by its key, and which key no company can have because the
/// operation itself answers there. One rule, asked when the order is placed and again when the company is opened.
/// </summary>
public interface IPortalAddresses
{
    /// <summary>The address of a company's portal, as it is typed in a browser.</summary>
    string Of(string key);

    bool IsOperation(string key);

    /// <summary>The address of the operation itself.</summary>
    string Operation { get; }
}
