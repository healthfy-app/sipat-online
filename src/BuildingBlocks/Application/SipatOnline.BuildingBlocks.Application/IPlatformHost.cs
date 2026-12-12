namespace SipatOnline.BuildingBlocks.Application;

/// <summary>Whether an address is the operation's own: the platform host or the base domain.</summary>
public interface IPlatformHost
{
    bool Matches(string host);
}
