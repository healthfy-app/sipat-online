using System.Text.Json.Serialization;

namespace SipatOnline.Learning.Application.Draws.Mine;

/// <summary>Where the draw of a training is, for a participant.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<MyDrawStage>))]
public enum MyDrawStage
{
    /// <summary>Not drawn yet: each day finished brings the person closer to the urn.</summary>
    Waiting = 0,

    /// <summary>Being drawn now; the winners are not shown yet.</summary>
    Running = 1,

    Published = 2,
}
