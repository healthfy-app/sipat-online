using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Endpoints.Catalog;

public sealed record UpdatePlatformCourseRequest(
    string? Title,
    string? Description,
    string? Status,
    bool GamificationEnabled,
    string? GameType = null)
{
    internal UpdateCourseDetailsCommand ToCommand(Guid courseId) => new(
        courseId, Title, Description,
        Enum.TryParse<PlatformCourseStatus>(Status, true, out var status) && Enum.IsDefined(status) ? status : null,
        GamificationEnabled, GameType);
}
