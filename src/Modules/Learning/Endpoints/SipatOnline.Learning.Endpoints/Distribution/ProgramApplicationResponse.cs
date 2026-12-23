using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Endpoints.Distribution;

/// <summary>What applying a program did: its days, and how many were made, changed or left as they were.</summary>
public sealed record ProgramApplicationResponse(int Days, int Created, int Updated, int Kept)
{
    public static ProgramApplicationResponse From(ProgramApplication application) =>
        new(application.Days, application.Created, application.Updated, application.Kept);
}
