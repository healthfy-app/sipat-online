namespace SipatOnline.Learning.Application.Conversion;

/// <summary>Why a video was not converted: in words for whoever sent it, and the technical reason, which only the job and the log keep.</summary>
public sealed record ConversionError(string Text, string? Detail = null)
{
    /// <summary>Both, for the job and the log.</summary>
    public string Whole => Detail is null ? Text : $"{Text} {Detail}";
}
