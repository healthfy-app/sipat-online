namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>What is written in a ticket that is good only for a while.</summary>
internal interface IEndingTicket
{
    /// <summary>The moment it ends, in seconds since 1970.</summary>
    long Ends { get; }
}
