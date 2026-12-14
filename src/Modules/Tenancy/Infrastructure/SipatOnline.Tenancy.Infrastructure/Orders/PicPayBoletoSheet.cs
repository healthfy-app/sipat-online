namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>What this server knows of one boleto it asked PicPay for. Only the press touches it, with its door locked.</summary>
internal sealed class PicPayBoletoSheet(DateTimeOffset since)
{
    private Lazy<Task<PicPayBoleto>>? boleto;
    private bool wasAsked;

    public DateTimeOffset Since { get; } = since;

    /// <summary>How many requests wait for it now.</summary>
    public int Readers { get; set; }

    /// <summary>It came with its line, and is its order's to keep or to take back.</summary>
    public bool IsGiven { get; set; }

    /// <summary>It is being taken back now: nobody may be given it meanwhile.</summary>
    public bool IsLeaving { get; set; }

    public bool IsFree => Readers == 0 && !IsLeaving;

    /// <summary>The boleto, or null when nobody knows what came of it.</summary>
    public PicPayBoleto? Known => boleto is { IsValueCreated: true, Value: { IsCompletedSuccessfully: true } made } ? made.Result : null;

    /// <summary>The boleto already asked for, or one asked for now; whoever issues it is told whether it is not the first time.</summary>
    public Lazy<Task<PicPayBoleto>> Ask(Func<bool, Task<PicPayBoleto>> issue)
    {
        if (boleto is null)
        {
            var isAgain = wasAsked;
            (boleto, wasAsked) = (new Lazy<Task<PicPayBoleto>>(() => issue(isAgain)), true);
        }

        return boleto;
    }

    /// <summary>Lets go of one that could not be issued; one that was issued, and only could not be read, stays.</summary>
    public void Drop(Lazy<Task<PicPayBoleto>> asked)
    {
        if (boleto == asked && Known is null) boleto = null;
    }
}
