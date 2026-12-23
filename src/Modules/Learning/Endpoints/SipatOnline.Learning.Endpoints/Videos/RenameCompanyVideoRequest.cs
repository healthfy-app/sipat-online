namespace SipatOnline.Learning.Endpoints.Videos;

/// <summary>The new name of a video, whoever changes it: the operation or the company it belongs to.</summary>
public sealed record RenameCompanyVideoRequest(string? Title);
