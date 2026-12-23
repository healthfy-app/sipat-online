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

/// <summary>A folder for the files of one piece of work; leaving it removes the folder with everything in it.</summary>
internal sealed class WorkFolder : IDisposable
{
    private readonly Action<Exception>? stayed;

    private WorkFolder(string path, Action<Exception>? stayed)
    {
        Path = path;
        this.stayed = stayed;
    }

    public string Path { get; }

    /// <param name="stayed">Told when the folder could not be removed: a file still held by a process that is ending. Never a
    /// reason to undo the work.</param>
    public static WorkFolder Create(string path, Action<Exception>? stayed = null)
    {
        Directory.CreateDirectory(path);
        return new WorkFolder(path, stayed);
    }

    public void Dispose()
    {
        try
        {
            ConversionWorkspace.DeleteFolder(Path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            stayed?.Invoke(exception);
        }
    }
}
