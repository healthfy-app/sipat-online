using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Help;

/// <summary>What nobody at a page hears about the help, for whoever runs the platform.</summary>
public interface IHelpLog
{
    /// <summary>Someone forgot the password and nobody was told: the company takes no requests (no reason), or this one was refused.</summary>
    void PasswordNotAsked(Guid tenantId, Guid userId, DomainError? refusal);
}
