namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>What this server knows of one boleto it asked PicPay for. Only the press touches it, with its door locked.</summary>
internal sealed class PicPayBoletoSheet(string account, DateTimeOffset since)
{
    private Lazy<Task<PicPayBoleto>>? boleto;
    private bool wasAsked;

    /// <summary>The account that issues it: another one knows nothing of it.</summary>
    public string Account { get; } = account;

    public DateTimeOffset Since { get; } = since;

    /// <summary>How many requests wait for it now.</summary>
    public int Readers { get; set; }

    /// <summary>When it came with its line, for its order to keep.</summary>
    public DateTimeOffset? GivenAt { get; set; }

    /// <summary>It is being taken back now: nobody may be given it meanwhile.</summary>
    public bool IsLeaving { get; set; }

    public bool IsFree => Readers == 0 && !IsLeaving;

    /// <summary>Whether its order may be about to keep it: until then nobody can say that it is loose.</summary>
    public bool IsArriving(DateTimeOffset now, TimeSpan keeping) => GivenAt is { } at && now - at < keeping;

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
