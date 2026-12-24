using SipatOnline.Learning.Application.CompanyCertificates;

namespace SipatOnline.Application.UnitTests.Learning.Fakes.Certificates;

/// <summary>What was put in the .zip: each name with its text.</summary>
internal sealed class FakeZipWriter : IZipWriter
{
    public List<(string Name, string Text)> Files { get; } = [];

    public async Task<Stream> WriteAsync(IAsyncEnumerable<ZipItem> items, CancellationToken token)
    {
        await foreach (var item in items.WithCancellation(token)) Files.Add((item.Name, await FakeCertificateArchive.ReadAsync(item.Content)));
        return Stream.Null;
    }
}
