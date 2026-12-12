namespace SipatOnline.Tenancy.Application.Mail;

/// <summary>
/// One round of the queue, with the server's settings: how many e-mails, how many tries each one has, how long one is held
/// while it leaves, the wait after the first failure (doubled after each, up to the longest) and how old one may be.
/// </summary>
public sealed record DeliverSiteMailsCommand(int Batch, int Attempts, TimeSpan Hold, TimeSpan FirstRetry, TimeSpan LongestRetry, TimeSpan Shelf);
