namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>How far the account's registration at the gateway went. Until it is approved, what it may charge and withdraw is limited.</summary>
public enum AccountApproval
{
    Approved,

    /// <summary>Everything was sent, and the gateway is looking at it.</summary>
    Waiting,

    /// <summary>The gateway still waits for something: a document, the data of the company.</summary>
    Pending,

    Rejected,
}
