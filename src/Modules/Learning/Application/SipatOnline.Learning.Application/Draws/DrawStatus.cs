using System.Text.Json.Serialization;

namespace SipatOnline.Learning.Application.Draws;

[JsonConverter(typeof(JsonStringEnumConverter<DrawStatus>))]
public enum DrawStatus
{
    /// <summary>Started: the rounds are being drawn; nobody but who manages sees it.</summary>
    Running = 0,

    /// <summary>The winners were shown to the participants.</summary>
    Published = 1,

    /// <summary>Given up before publishing; kept for the record.</summary>
    Cancelled = 2,
}
