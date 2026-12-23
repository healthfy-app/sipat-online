namespace SipatOnline.Learning.Endpoints.Catalog;

public sealed record CreatePlatformCourseRequest(
    string? Title,
    string? Description,
    bool GamificationEnabled = false);
