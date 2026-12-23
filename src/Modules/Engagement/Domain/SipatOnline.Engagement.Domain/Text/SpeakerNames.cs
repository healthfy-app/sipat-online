using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Domain.Text;

/// <summary>How who writes is named where their own name is not shown.</summary>
public static class SpeakerNames
{
    /// <summary>The operation, whoever of it wrote.</summary>
    public const string Operation = PlatformTeam.Name;

    /// <summary>The company answering, to who is not of the units of the one who answered.</summary>
    public const string Company = "Administração";

    /// <summary>Someone whose account is gone.</summary>
    public const string Unknown = "Colaborador";
}
