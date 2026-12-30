using System.Text.Json.Serialization;

namespace SipatOnline.Learning.Domain.Games;

/// <summary>Two cards that go together. In the memory game the first one may be a picture: one card shows it and the other the text.</summary>
/// <param name="ImageUrl">The picture of the first card. Not written when there is none: another field would make every day already delivered look changed.</param>
public sealed record GamePair(string First, string Second,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ImageUrl = null);
