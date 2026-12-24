namespace SipatOnline.Tenancy.Application.Orders.Charging;

/// <summary>
/// When a round stops asking the gateway: one charge it cannot read does not hold the others, and this many in a row mean
/// that the gateway itself is away.
/// </summary>
public sealed class GatewayPatience
{
    private const int Most = 3;

    private int failed;

    /// <summary>Counts an answer and says whether the next charge is worth asking about.</summary>
    public bool GoesOnAfter(bool isAnswered)
    {
        failed = isAnswered ? 0 : failed + 1;
        return failed < Most;
    }
}
