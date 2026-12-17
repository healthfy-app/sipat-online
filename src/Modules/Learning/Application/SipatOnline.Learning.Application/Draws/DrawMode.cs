using System.Text.Json.Serialization;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>How the draw is split: one urn for the whole company (or the units picked), or one urn and its own prizes per unit.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<DrawMode>))]
public enum DrawMode
{
    Company = 0,
    Unit = 1,
}
