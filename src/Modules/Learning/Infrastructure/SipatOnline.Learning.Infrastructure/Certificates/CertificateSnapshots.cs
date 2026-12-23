using System.Text.Json;
using SipatOnline.Infrastructure.Persistence.Learning;
using SipatOnline.Learning.Application.Certificates;

namespace SipatOnline.Learning.Infrastructure.Certificates;

/// <summary>A certificate as its row keeps it: whole, in JSON, exactly as it was issued.</summary>
internal static class CertificateSnapshots
{
    public static string Write(ParticipationCertificate certificate) => JsonSerializer.Serialize(certificate, SnapshotJson.Options);

    public static ParticipationCertificate Read(string snapshotJson) =>
        JsonSerializer.Deserialize<ParticipationCertificate>(snapshotJson, SnapshotJson.Options)
            ?? throw new InvalidOperationException("The stored certificate snapshot is invalid.");
}
