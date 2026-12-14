using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Quotes;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>A document with nothing but its first bytes: the drawing has its own test.</summary>
internal sealed class FakeQuoteDocument : IQuoteDocument
{
    public static readonly byte[] Bytes = "%PDF"u8.ToArray();

    public byte[] Render(QuoteRequest request, PaymentsState ways) => Bytes;
}
