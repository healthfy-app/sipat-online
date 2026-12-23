using SipatOnline.Tenancy.Application.Quotes;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>A ceiling a test sets by hand: how many quotes may still go by e-mail, and to whom the ones given went.</summary>
internal sealed class FakeQuoteMailCeiling : IQuoteMailCeiling
{
    public int Left { get; set; } = int.MaxValue;

    public List<string> Taken { get; } = [];

    public bool TryTake(string recipient)
    {
        if (Left <= 0) return false;
        Left--;
        Taken.Add(recipient);
        return true;
    }
}
