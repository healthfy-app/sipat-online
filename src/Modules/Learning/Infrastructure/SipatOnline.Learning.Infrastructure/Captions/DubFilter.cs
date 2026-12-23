using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>The ffmpeg filter of a dub.</summary>
public static class DubFilter
{
    private const string Shape = "aresample=44100,aformat=sample_fmts=fltp:channel_layouts=stereo";

    /// <summary>Lowers the original (input 0) and lays every clip (inputs 1..n) on it.</summary>
    public static string For(IReadOnlyList<DubClip> clips, double originalVolume)
    {
        var filter = new StringBuilder();
        filter.Append(CultureInfo.InvariantCulture, $"[0:a]{Shape},volume={originalVolume:0.###}[bg];");
        for (var index = 0; index < clips.Count; index++)
        {
            var delay = (long)Math.Round(clips[index].Start * 1000);
            filter.Append(CultureInfo.InvariantCulture, $"[{index + 1}:a]{Shape},atempo={clips[index].Tempo:0.###},adelay={delay}:all=1[d{index}];");
        }

        filter.Append("[bg]");
        for (var index = 0; index < clips.Count; index++) filter.Append(CultureInfo.InvariantCulture, $"[d{index}]");
        filter.Append(CultureInfo.InvariantCulture, $"amix=inputs={clips.Count + 1}:duration=first:normalize=0:dropout_transition=0[out]");
        return filter.ToString();
    }
}
