using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Conversion;

/// <summary>
/// One conversion: the original made into the versions of its <see cref="RenditionPlan"/>, stored, and recorded by
/// <see cref="ConversionResults"/>. Stores nothing more as soon as the job is no longer this instance's.
/// </summary>
public sealed class ConversionRun(IConversionBench bench, ConversionResults results)
{
    public const string OriginalGone = "O arquivo enviado não foi encontrado para a conversão. Envie o vídeo de novo.";

    public async Task<ConversionOutcome> ConvertAsync(ClaimedConversionJob job, ConversionLease lease, CancellationToken cancellationToken)
    {
        if (await results.IsReadyAsync(job.VideoId, cancellationToken) is not { } isReady)
            return ConversionOutcome.Failure(ConversionResults.DeletedBefore);

        using var work = bench.Open(job);
        if (!await work.BringOriginalAsync(cancellationToken)) return ConversionOutcome.Failure(OriginalGone);

        var plan = isReady ? RenditionPlan.ForReadyVideo() : RenditionPlan.ForUpload(await work.OriginalLinesAsync(cancellationToken));
        foreach (var rendition in plan.Renditions)
        {
            if (await work.MakeAsync(rendition, cancellationToken) is { } error)
                return ConversionOutcome.Failure($"Não foi possível converter o vídeo: {error}");
        }

        var made = plan.AddsSd480Only ? null : await work.InspectAsync(cancellationToken);
        foreach (var rendition in plan.Renditions)
        {
            if (lease.IsLost) return ConversionOutcome.Lost;

            await work.StoreAsync(rendition, cancellationToken);
        }

        var converted = made is null ? null : new ConvertedVideo(plan.MakesFhd1080, made.SizeBytes, made.DurationMilliseconds);
        return await results.RecordAsync(job, plan, converted, made?.Picture, cancellationToken) switch
        {
            ConversionEnd.Lost => ConversionOutcome.Lost,
            ConversionEnd.Deleted => ConversionOutcome.Failure(ConversionResults.DeletedDuring),
            _ => ConversionOutcome.Converted(plan)
        };
    }
}
