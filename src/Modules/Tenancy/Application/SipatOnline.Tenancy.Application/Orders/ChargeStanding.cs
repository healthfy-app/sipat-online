namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>Where the last charge of an order stands, for whoever is about to make another.</summary>
public enum ChargeStanding
{
    /// <summary>There is none, or it can no longer be paid: another may take its place.</summary>
    Over,

    /// <summary>The buyer can still pay it: a Pix inside its time.</summary>
    Open,

    /// <summary>A card that was sent and may yet be charged. Nothing else is charged until its answer comes.</summary>
    Held,
}
