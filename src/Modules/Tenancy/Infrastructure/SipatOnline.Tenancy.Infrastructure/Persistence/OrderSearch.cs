using System.Text.RegularExpressions;
using SipatOnline.Infrastructure.Persistence.Tenancy;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

/// <summary>Finds orders of the site by what the operation typed: the company, its address, the buyer, the e-mail, the number, the CNPJ or the telephone.</summary>
internal static class OrderSearch
{
    /// <summary>Where the last eight characters of an order's id start, once written with its dashes: the end of the number the buyer sees.</summary>
    private const int NumberEnd = 28;

    public static IQueryable<SiteOrderEntity> Matching(this IQueryable<SiteOrderEntity> orders, string? typed)
    {
        if (TypedSearch.Of(typed) is not { } search) return orders;
        var (words, digits, end) = (search.Words, search.Digits, search.OrderEnd);
        return orders.Where(item =>
            Regex.IsMatch(item.Company, words, RegexOptions.IgnoreCase) || Regex.IsMatch(item.Key, words, RegexOptions.IgnoreCase) ||
            Regex.IsMatch(item.Name, words, RegexOptions.IgnoreCase) || Regex.IsMatch(item.Email, words, RegexOptions.IgnoreCase) ||
            (digits != null && (item.Cnpj.Contains(digits) || item.Phone.Contains(digits))) ||
            (end != null && item.Id.ToString().Substring(NumberEnd).Contains(end)));
    }
}
