namespace SipatOnline.Tenancy.Application.Quotes;

/// <summary>
/// Tells SIPAT Online that a quote was made. It only takes the request in: the e-mail leaves afterwards, so the visitor's
/// PDF never waits for a mail server, and a mail server that fails loses nothing, since the quote is already kept.
/// </summary>
public interface IQuoteRequestAlert
{
    void Raise(QuoteRequest request);
}
