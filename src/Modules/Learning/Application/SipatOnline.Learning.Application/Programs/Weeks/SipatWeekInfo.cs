namespace SipatOnline.Learning.Application.Programs.Weeks;

/// <summary>A company's training as Conteúdo and the editor need it: which training, of which company, it is.</summary>
public sealed record SipatWeekInfo(Guid CourseId, Guid SipatEventId, Guid TenantId, string SipatTitle, string CompanyName, string SipatStatus,
    DateTimeOffset StartsAt, DateTimeOffset EndsAt, int Days);
