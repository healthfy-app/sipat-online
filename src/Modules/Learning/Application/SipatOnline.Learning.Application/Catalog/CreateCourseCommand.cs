namespace SipatOnline.Learning.Application.Catalog;

public sealed record CreateCourseCommand(string? Title, string? Description, bool GamificationEnabled);
