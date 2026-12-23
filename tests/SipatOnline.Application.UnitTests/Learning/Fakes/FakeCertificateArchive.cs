using System.Text;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Certificates;
using SipatOnline.Learning.Application.Certificates.Archive;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>An archive in memory, a renderer that writes whose certificate it is and with how many pictures, and what went wrong.</summary>
internal sealed class FakeCertificateArchive : ICertificateArchive, ICertificatePdfRenderer, ICertificateArchiveLog
{
    public bool IsAvailable { get; set; } = true;

    /// <summary>It does not answer.</summary>
    public bool IsDown { get; set; }

    public Dictionary<string, string> Saved { get; } = [];

    public List<Guid> Failures { get; } = [];

    /// <summary>What the rounds told of: "issued 2", "placed 1".</summary>
    public List<string> Told { get; } = [];

    public Task SaveAsync(string key, byte[] document, CancellationToken token)
    {
        if (IsDown) throw new IOException("The archive is down.");
        Saved[key] = Encoding.UTF8.GetString(document);
        return Task.CompletedTask;
    }

    public Task<Stream?> OpenReadAsync(string key, CancellationToken token) => IsDown
        ? throw new IOException("The archive is down.")
        : Task.FromResult<Stream?>(Saved.TryGetValue(key, out var document) ? new MemoryStream(Encoding.UTF8.GetBytes($"saved {document}")) : null);

    public Task<bool> MoveAsync(string from, string to, CancellationToken token)
    {
        if (!Saved.Remove(from, out var document)) return Task.FromResult(false);
        Saved[to] = document;
        return Task.FromResult(true);
    }

    public byte[] Render(ParticipationCertificate certificate)
    {
        var pictures = new[] { certificate.Template?.Cover, certificate.Template?.Emblem, certificate.Template?.Footer }.Count(picture => picture is not null);
        return Encoding.UTF8.GetBytes($"{certificate.ParticipantName}:{pictures}");
    }

    public void Issued(int count) => Told.Add($"issued {count}");

    public void Placed(int count) => Told.Add($"placed {count}");

    public void NotPlaced(Guid certificateId, Exception failure) => Failures.Add(certificateId);

    public void NotRead(Guid certificateId, Exception failure) => Failures.Add(certificateId);

    /// <summary>The text of a PDF of the test.</summary>
    public static async Task<string> ReadAsync(Stream document)
    {
        using var reader = new StreamReader(document);
        return await reader.ReadToEndAsync();
    }
}
