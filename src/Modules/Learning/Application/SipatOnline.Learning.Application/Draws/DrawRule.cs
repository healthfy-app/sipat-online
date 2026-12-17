using System.Text.Json.Serialization;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>Who goes into the urn.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<DrawRule>))]
public enum DrawRule
{
    /// <summary>Who finished every day of the training.</summary>
    Completed = 0,

    /// <summary>Who finished at least half of its days.</summary>
    Half = 1,

    /// <summary>Everyone the training was given to.</summary>
    Everyone = 2,
}
