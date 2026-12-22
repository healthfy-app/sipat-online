namespace SipatOnline.Learning.Application.Conversion;

/// <summary>How the record of a finished conversion ended.</summary>
public enum ConversionEnd
{
    /// <summary>The video got its versions.</summary>
    Converted,

    /// <summary>Another worker owns the job now: nothing was recorded.</summary>
    Lost,

    /// <summary>The video was deleted while converting: its files went too.</summary>
    Deleted
}
