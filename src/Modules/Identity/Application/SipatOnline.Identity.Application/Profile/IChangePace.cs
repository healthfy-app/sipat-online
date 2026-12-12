namespace SipatOnline.Identity.Application.Profile;

/// <summary>How often someone may change what the others see of them: the pace the chat keeps for what they write.</summary>
public interface IChangePace
{
    bool MayChange(Guid userId);
}
