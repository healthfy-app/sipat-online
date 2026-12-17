using System.Text.Json.Serialization;

namespace SipatOnline.Learning.Application.Draws;

[JsonConverter(typeof(JsonStringEnumConverter<DrawPickKind>))]
public enum DrawPickKind
{
    Winner = 0,

    /// <summary>Drawn, but not there to take the prize: someone else is drawn for the same round.</summary>
    Absent = 1,

    /// <summary>The round had nobody left in its urn.</summary>
    Skipped = 2,
}
