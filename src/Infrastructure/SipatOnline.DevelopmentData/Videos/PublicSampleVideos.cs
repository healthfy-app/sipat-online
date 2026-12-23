using SipatOnline.Learning.Application.Certificates;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Contracts;

namespace SipatOnline.DevelopmentData.Videos;

/// <summary>Finds the sample a lesson names: <c>development:</c> and the name of the video.</summary>
public sealed class PublicSampleVideos(SampleVideosOptions options) : ISampleVideos
{
    /// <summary>What a lesson writes to play a sample.</summary>
    public static string Reference(string name) => CertificateRules.DemonstrationReference + name;

    /// <summary>The sample a lesson plays; null for any other video.</summary>
    public SampleVideo? Find(string reference) =>
        reference.StartsWith(CertificateRules.DemonstrationReference, StringComparison.Ordinal)
            ? options.Videos.GetValueOrDefault(reference[CertificateRules.DemonstrationReference.Length..])
            : null;

    /// <summary>The sample a lesson of the development data plays: one that is not there is a mistake in the data.</summary>
    public SampleVideo Get(string reference) =>
        Find(reference) ?? throw new InvalidOperationException($"The development data plays {reference}, which is not one of the samples.");

    public string? AddressOf(string reference) => Find(reference)?.Url;
}
