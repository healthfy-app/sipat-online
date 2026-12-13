namespace SipatOnline.BuildingBlocks.Application;

/// <summary>The IBGE's seven-digit city codes: the first two digits are the state, from 11 (Rondônia) to 53 (Distrito Federal).</summary>
public static class CityCodes
{
    public const int First = 1_100_000;
    public const int Last = 5_399_999;
}
