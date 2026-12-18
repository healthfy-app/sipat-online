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

    /// <summary>Set ahead on a day of the training, at an hour: the urn is fixed and the winners drawn at that hour, by the platform.</summary>
    Scheduled = 3,
}
