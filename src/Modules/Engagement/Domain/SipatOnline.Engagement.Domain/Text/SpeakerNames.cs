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

    /// <summary>Who of the operation made an export, when the account is gone: only the operation exports.</summary>
    public const string GoneOperator = "Operação";

    /// <summary>Who reported a message: never named (Lei 14.457/2022, art. 23, II).</summary>
    public const string Reporter = "Uma pessoa do grupo";

    /// <param name="name">The person's name; null when their account is gone.</param>
    /// <param name="operation">They wrote as the operation, which never tells who of it wrote.</param>
    public static string Of(string? name, bool operation = false) => operation ? Operation : name ?? Unknown;
}
