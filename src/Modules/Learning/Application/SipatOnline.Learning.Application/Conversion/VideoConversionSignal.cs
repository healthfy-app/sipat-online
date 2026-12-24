namespace SipatOnline.Learning.Application.Conversion;

/// <summary>Wakes the conversion worker as soon as an upload is queued, instead of the next time it looks.</summary>
public sealed class VideoConversionSignal : WorkerSignal;
