namespace SipatOnline.Sipats.Application.Sipats;

/// <summary>How the history of a company writes what was done to a training. The subject is the training.</summary>
public static class SipatAuditActions
{
    public const string Created = "sipat.created";
    public const string Updated = "sipat.updated";
    public const string Published = "sipat.published";
    public const string Cancelled = "sipat.cancelled";
    public const string Reactivated = "sipat.reactivated";
}
