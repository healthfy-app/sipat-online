namespace SipatOnline.Learning.Application.Quality;

[System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter))]
public enum QualityLevel
{
    Good,
    Attention,
    Poor
}
