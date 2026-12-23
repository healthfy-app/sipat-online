using System.ComponentModel;
using System.Diagnostics;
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

namespace SipatOnline.Learning.Infrastructure.Conversion;

/// <summary>Runs ffmpeg and ffprobe: at low priority when asked, and never past their time nor a cancellation.</summary>
internal static class FfmpegProcess
{
    /// <summary>ffmpeg is chatty; only the last part of what it says is kept, so a long conversion cannot grow memory.</summary>
    private const int KeptError = 2000;

    public static async Task<ProcessRun> RunAsync(
        string fileName, IReadOnlyList<string> arguments, TimeSpan timeout, bool lowPriority, CancellationToken cancellationToken)
    {
        using var process = new Process { StartInfo = Describe(fileName, arguments) };
        process.Start();
        if (lowPriority) Lower(process);
        process.StandardInput.Close();
        var output = process.StandardOutput.ReadToEndAsync(CancellationToken.None);
        var error = ReadTailAsync(process.StandardError);

        using var timeoutSource = new CancellationTokenSource(timeout);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutSource.Token);
        try
        {
            await process.WaitForExitAsync(linked.Token);
        }
        catch (OperationCanceledException)
        {
            Kill(process);
            await process.WaitForExitAsync(CancellationToken.None);
            await Task.WhenAll(output, error).ContinueWith(_ => { }, TaskScheduler.Default);
            return new ProcessRun(-1, string.Empty, string.Empty, timeoutSource.IsCancellationRequested, !timeoutSource.IsCancellationRequested);
        }

        return new ProcessRun(process.ExitCode, await output, await error, false, false);
    }

    private static ProcessStartInfo Describe(string fileName, IReadOnlyList<string> arguments)
    {
        var info = new ProcessStartInfo(fileName)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = true,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        foreach (var argument in arguments) info.ArgumentList.Add(argument);
        return info;
    }

    private static void Lower(Process process)
    {
        try
        {
            process.PriorityClass = ProcessPriorityClass.Idle;
        }
        catch (Exception exception) when (exception is InvalidOperationException or Win32Exception or NotSupportedException)
        {
            // The OS refused to lower the priority; the conversion still runs at normal priority.
        }
    }

    private static void Kill(Process process)
    {
        try
        {
            process.Kill(entireProcessTree: true);
        }
        catch (Exception exception) when (exception is InvalidOperationException or Win32Exception or AggregateException)
        {
            // The process already ended.
        }
    }

    private static async Task<string> ReadTailAsync(StreamReader reader)
    {
        var tail = new StringBuilder();
        var buffer = new char[4096];
        int read;
        while ((read = await reader.ReadAsync(buffer)) > 0)
        {
            tail.Append(buffer, 0, read);
            if (tail.Length > KeptError) tail.Remove(0, tail.Length - KeptError / 2);
        }

        return tail.ToString();
    }
}
