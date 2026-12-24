namespace SipatOnline.Learning.Infrastructure.Conversion;

/// <summary>The speech of a whole video taken out of it: an mp3 to be listened to, and its bare samples, to be measured.</summary>
public sealed record WholeSpeech(string AudioPath, string SamplesPath);
