namespace SipatOnline.Learning.Contracts;

/// <summary>How a video looks outside the trainings.</summary>
/// <param name="Title">Its name in the library or, without it there, in the lessons; null when nobody has it any more.</param>
/// <param name="Provider">Who plays it: "Sipat" (the library's own), "YouTube" or "Vimeo".</param>
/// <param name="Picture">Where its picture is; null without one.</param>
/// <param name="Frame">A file to take a frame of, for a video without a picture; null when there is none to take it of.</param>
public sealed record VideoCard(string? Title, string Provider, string? Picture, string? Frame);
