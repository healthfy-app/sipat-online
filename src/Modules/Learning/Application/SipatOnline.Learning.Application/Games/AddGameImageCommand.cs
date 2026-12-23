namespace SipatOnline.Learning.Application.Games;

/// <param name="Picture">None when nothing was sent, or something too large to be read.</param>
public sealed record AddGameImageCommand(byte[]? Picture);
