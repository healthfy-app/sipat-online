using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Application.Quotes;

/// <summary>
/// The quote SIPAT Online signs and sends has a price of its own table, and a number with nothing but letters, digits
/// and hyphens: the door is open to anyone, and what came in it goes out on our letterhead.
/// </summary>
public static class SignedQuote
{
    public static bool IsOurs(CompanyPlan plan, int people, decimal value, string number) =>
        PlanPrices.Of(plan, people) == (people, value) && number.All(character => char.IsAsciiLetterOrDigit(character) || character == '-');
}
