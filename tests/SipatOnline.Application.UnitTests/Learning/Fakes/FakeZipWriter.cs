using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.CompanyCertificates;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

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
