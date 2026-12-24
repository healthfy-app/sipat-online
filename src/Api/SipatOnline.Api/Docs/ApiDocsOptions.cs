namespace SipatOnline.Api.Docs;

/// <summary>The page of the API, under <c>SipatOnline:ApiDocs</c>.</summary>
public sealed class ApiDocsOptions
{
    public const string SectionName = "SipatOnline:ApiDocs";

    /// <summary>
    /// Whether the page also sends requests, with the session of whoever opened it. Off unless said otherwise: where the data
    /// is real, one click there would be a real change.
    /// </summary>
    public bool SendsRequests { get; set; }
}
