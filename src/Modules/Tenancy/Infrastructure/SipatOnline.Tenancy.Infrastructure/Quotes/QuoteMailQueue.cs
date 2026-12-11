using System.Threading.Channels;
using SipatOnline.Tenancy.Application.Quotes;

namespace SipatOnline.Tenancy.Infrastructure.Quotes;

/// <summary>
/// The quotes waiting for their e-mail. The request only drops the quote here and answers; <see cref="QuoteMailSender"/>
/// sends them one by one. A full queue (a flood) drops the e-mail, never the quote, which is already kept.
/// </summary>
public sealed class QuoteMailQueue : IQuoteRequestAlert
{
    private readonly Channel<QuoteRequest> channel = Channel.CreateBounded<QuoteRequest>(
        new BoundedChannelOptions(500) { FullMode = BoundedChannelFullMode.DropWrite, SingleReader = true });

    public ChannelReader<QuoteRequest> Reader => channel.Reader;

    public void Raise(QuoteRequest request) => channel.Writer.TryWrite(request);
}
