using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.Certificates;

namespace SipatOnline.Learning.Endpoints.Certificates;

/// <summary>How the routes hand over the PDF of a certificate.</summary>
public static class CertificateFiles
{
    private const string Pdf = "application/pdf";

    /// <summary>
    /// Downloaded; with <paramref name="inline"/>, shown in the browser's own viewer (the pages open it in a new tab),
    /// keeping its name for when it is saved from there.
    /// </summary>
    public static Results<FileStreamHttpResult, ProblemHttpResult> Answer(
        this Result<CertificatePdf> found, HttpContext context, bool? inline) => found.ToHttp(certificate =>
    {
        if (inline != true) return TypedResults.File(certificate.Document, Pdf, certificate.FileName);
        context.Response.Headers.ContentDisposition = $"inline; filename=\"{certificate.FileName}\"";
        return TypedResults.File(certificate.Document, Pdf);
    });
}
