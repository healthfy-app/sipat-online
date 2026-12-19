using System.Text.Json.Serialization;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>How many chances each person in the urn has.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<DrawChances>))]
public enum DrawChances
{
    One = 0,

    /// <summary>One chance per day finished (at least one).</summary>
    PerDay = 1,
}
